using Fip.Strive.Application.Features.Jobs;
using Fip.Strive.Application.Features.Jobs.Models;
using Fip.Strive.Application.Features.Jobs.Services;
using Fip.Strive.Application.Features.Jobs.Services.Contracts;
using Fip.Strive.Application.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fip.Strive.IntegrationTests.Fixtures;

/// <summary>
/// A private migrated database plus the job services, registered the way the app registers them —
/// so the tests exercise the real composition rather than a hand-wired variant of it.
/// </summary>
public sealed class JobHarness : IAsyncDisposable
{
    private readonly string _connectionString;
    private readonly ServiceProvider _provider;

    private JobHarness(string connectionString, Action<IServiceCollection>? configure)
    {
        _connectionString = connectionString;

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddOptions();
        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<StriveContext>(builder => builder.UseNpgsql(connectionString));

        services.AddSingleton<JobSignal>();
        services.AddSingleton<IJobNotifier, JobNotifier>();
        services.AddScoped<IJobQueue, JobQueue>();
        services.AddScoped<IJobStore, JobStore>();
        services.AddScoped<IJobReader, JobReader>();

        // Short poll so a test never waits five seconds for the pump to look again.
        services.Configure<JobOptions>(options =>
            options.PollInterval = TimeSpan.FromMilliseconds(100)
        );

        // Handlers and anything they need are registered by the caller, exactly as a feature
        // registers its own handler in Registration.
        configure?.Invoke(services);

        services.AddSingleton<IJobRegistry, JobRegistry>();

        _provider = services.BuildServiceProvider();
    }

    /// <remarks>
    /// No default on <paramref name="configure"/>: with one, a bare <c>CreateAsync(fixture)</c>
    /// would match this and the params overload equally and fail to compile.
    /// </remarks>
    public static async Task<JobHarness> CreateAsync(
        PostgresFixture fixture,
        Action<IServiceCollection> configure
    )
    {
        var harness = new JobHarness(await fixture.CreateDatabaseAsync(), configure);

        await using var context = harness.CreateContext();
        await context.Database.MigrateAsync();

        return harness;
    }

    /// <summary>Registers stateless stub handlers, which is all most job tests need.</summary>
    /// <remarks>
    /// Each stub's identity is taken off the instance rather than off its type, which is what a
    /// stub whose version varies per test needs — see <see cref="IJobComponentSource"/> for why
    /// the real handlers declare theirs statically instead.
    /// </remarks>
    public static Task<JobHarness> CreateAsync(
        PostgresFixture fixture,
        params IJobHandler[] handlers
    ) => CreateAsync(fixture, services =>
        {
            foreach (var handler in handlers)
            {
                services.AddScoped(_ => handler);
                services.AddSingleton(
                    new JobComponent(handler.Kind, handler.ComponentId, handler.Version)
                );
            }
        });

    /// <summary>A context outside the provider, so assertions read the database, not a tracker.</summary>
    public StriveContext CreateContext() =>
        new(new DbContextOptionsBuilder<StriveContext>().UseNpgsql(_connectionString).Options);

    public AsyncServiceScope Scope() => _provider.CreateAsyncScope();

    public T Resolve<T>()
        where T : notnull => _provider.GetRequiredService<T>();

    public async Task<EnqueueResult> EnqueueAsync(
        string kind,
        string targetKey,
        object? payload = null
    )
    {
        await using var scope = Scope();
        return await scope
            .ServiceProvider.GetRequiredService<IJobQueue>()
            .EnqueueAsync(kind, targetKey, payload);
    }

    /// <summary>Writes a job row directly, so a test can start from any state.</summary>
    public async Task<Guid> SeedAsync(
        string kind,
        string targetKey,
        JobState state,
        int attempts = 0,
        DateTimeOffset? enqueued = null
    )
    {
        var job = new Job
        {
            Id = Guid.CreateVersion7(),
            Kind = kind,
            TargetKey = targetKey,
            ComponentId = kind,
            ComponentVersion = 1,
            State = state,
            Attempts = attempts,
            EnqueuedUtc = enqueued ?? DateTimeOffset.UtcNow,
            StartedUtc = state == JobState.Running ? DateTimeOffset.UtcNow : null,
        };

        await using var context = CreateContext();
        context.Jobs.Add(job);
        await context.SaveChangesAsync();

        return job.Id;
    }

    /// <summary>`using`, not `await using`: BackgroundService implements IDisposable only.</summary>
    public JobRunner CreateRunner() =>
        new(
            _provider,
            Resolve<JobSignal>(),
            Resolve<IJobNotifier>(),
            Resolve<IOptions<JobOptions>>(),
            TimeProvider.System,
            Resolve<ILogger<JobRunner>>()
        );

    /// <summary>
    /// Starts a runner, waits for the queue to drain, then stops it. Bounded by a hard timeout so a
    /// hung handler fails the test rather than the suite.
    /// </summary>
    public async Task RunUntilIdleAsync(TimeSpan? timeout = null, bool enabled = true)
    {
        Resolve<IOptions<JobOptions>>().Value.Enabled = enabled;

        using var runner = CreateRunner();
        await runner.StartAsync(CancellationToken.None);

        var deadline = DateTimeOffset.UtcNow + (timeout ?? TimeSpan.FromSeconds(60));

        while (DateTimeOffset.UtcNow < deadline)
        {
            await using var context = CreateContext();

            // Anything not in a terminal state, rather than Pending and Running by name: step 3
            // made Stale claimable, and a run that called itself idle while a stale unit sat
            // there would stop the host just as the pump claimed it — leaving the row released
            // back to Pending, which reads like a failure to run it at all.
            var outstanding = await context.Jobs.CountAsync(job =>
                job.State != JobState.Succeeded && job.State != JobState.Failed
            );

            if (outstanding == 0)
                break;

            await Task.Delay(50);
        }

        await runner.StopAsync(CancellationToken.None);
    }

    /// <summary>
    /// Starts a runner, waits until a job is actually running, then drops it without a graceful
    /// stop and leaves the row marked <c>Running</c> — the state a killed process leaves behind,
    /// and the state startup recovery exists to clean up.
    /// </summary>
    public async Task KillMidRunAsync(TimeSpan? timeout = null)
    {
        Resolve<IOptions<JobOptions>>().Value.Enabled = true;

        var runner = CreateRunner();
        await runner.StartAsync(CancellationToken.None);

        var deadline = DateTimeOffset.UtcNow + (timeout ?? TimeSpan.FromSeconds(30));
        var sawRunning = false;

        while (DateTimeOffset.UtcNow < deadline)
        {
            await using var context = CreateContext();

            if (await context.Jobs.AnyAsync(job => job.State == JobState.Running))
            {
                sawRunning = true;
                break;
            }

            await Task.Delay(10);
        }

        Assert.True(sawRunning, "no job started running, so nothing was interrupted");

        // Dispose without StopAsync: cancels, does not drain.
        runner.Dispose();

        // An in-process runner cancels cooperatively, so its worker still gets to release the job —
        // which a killed process would not. Let that settle, then put the row back the way a hard
        // kill leaves it. Forcing it is the whole point: otherwise this tests a graceful stop.
        await Task.Delay(500);

        await using var writer = CreateContext();
        await writer
            .Jobs.Where(job => job.State != JobState.Succeeded)
            .ExecuteUpdateAsync(setters =>
                setters
                    .SetProperty(job => job.State, JobState.Running)
                    .SetProperty(job => job.StartedUtc, DateTimeOffset.UtcNow)
            );
    }

    public async ValueTask DisposeAsync()
    {
        await using (var context = CreateContext())
        {
            await context.Database.EnsureDeletedAsync();
        }

        await _provider.DisposeAsync();
    }
}
