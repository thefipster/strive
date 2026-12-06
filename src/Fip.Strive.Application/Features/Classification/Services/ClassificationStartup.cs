using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fip.Strive.Application.Features.Classification.Services;

/// <summary>
/// Runs the invalidation sweep once at startup, then queues anything never looked at. Startup is
/// the moment the classifier set can have changed — the set is the code, and the code changed by
/// being deployed — so it is the one place a sweep has to happen without being asked for.
/// </summary>
public sealed class ClassificationStartup(
    IServiceProvider services,
    ILogger<ClassificationStartup> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = services.CreateAsyncScope();
            var scheduler = scope.ServiceProvider.GetRequiredService<IClassificationScheduler>();

            // Sweep first. An entry that is both stale and unqueued then gets marked once rather
            // than queued and immediately marked stale behind the queue it is already in.
            var stale = await scheduler.SweepStaleAsync(stoppingToken);
            var queued = await scheduler.QueueUnclassifiedAsync(stoppingToken);

            logger.LogInformation(
                "Classification startup: {Stale} units stale, {Queued} queued",
                stale,
                queued
            );
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shut down before the sweep finished. The next start does it again from scratch:
            // nothing here is incremental, so a partial sweep costs a repeat rather than
            // correctness.
        }
        catch (Exception exception)
        {
            // An exception escaping ExecuteAsync stops the host by default, and this runs on the
            // cold start where the database is least likely to be reachable. A missed sweep means
            // a stale classification stays visible until the next restart or until someone presses
            // the button on the coverage page; taking the whole site down instead is worse.
            logger.LogError(
                exception,
                "The classification startup sweep failed; stale classifications will not be "
                    + "re-queued until the next start or a manual run"
            );
        }
    }
}
