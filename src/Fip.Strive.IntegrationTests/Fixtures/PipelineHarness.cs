using Fip.Strive.Application;
using Fip.Strive.Application.Features.Classification.Services;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Fip.Strive.Application.Features.Import.Services;
using Fip.Strive.Application.Features.Import.Services.Contracts;
using Fip.Strive.Application.Features.Jobs.Services;
using Fip.Strive.Application.Features.Jobs.Services.Contracts;
using Fip.Strive.Application.Features.Storage;
using Fip.Strive.Application.Features.Storage.Services;
using Fip.Strive.Application.Features.Storage.Services.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace Fip.Strive.IntegrationTests.Fixtures;

/// <summary>
/// A job harness whose provider also holds the storage, importer and classifier set the pipeline's
/// handlers need, registered with the same lifetimes the app uses — so what these tests exercise is
/// the real composition rather than a hand-wired variant of it.
/// </summary>
/// <remarks>
/// Both handlers, because unpacking queues classification on its way out: an import that did not
/// would leave its files uncatalogued by vendor until someone noticed, and a harness holding only
/// one of the two could not show that it does.
/// </remarks>
public sealed class PipelineHarness : IAsyncDisposable
{
    private readonly string _root;

    private PipelineHarness(string root, StoragePaths paths, string archiveDirectory)
    {
        _root = root;
        Paths = paths;
        ArchiveDirectory = archiveDirectory;
    }

    public JobHarness Jobs { get; private set; } = default!;

    public StoragePaths Paths { get; }

    public string ArchiveDirectory { get; }

    public IStagingArea Staging => Jobs.Resolve<IStagingArea>();

    public IClassifierRegistry Classifiers => Jobs.Resolve<IClassifierRegistry>();

    public static async Task<PipelineHarness> CreateAsync(PostgresFixture fixture)
    {
        var root = Path.Combine(Path.GetTempPath(), "strive-tests", Guid.NewGuid().ToString("n"));

        var paths = new StoragePaths(Path.Combine(root, "data"));
        paths.EnsureCreated();

        var archiveDirectory = Path.Combine(root, "archives");
        Directory.CreateDirectory(archiveDirectory);

        var harness = new PipelineHarness(root, paths, archiveDirectory);

        harness.Jobs = await JobHarness.CreateAsync(fixture, services =>
        {
            services.AddSingleton(paths);

            // Registers IOptions<StorageOptions> at its defaults, which is where the importer
            // takes its expansion ceilings from.
            services.Configure<StorageOptions>(_ => { });

            services.AddSingleton<IBlobStore, BlobStore>();
            services.AddSingleton<IStagingArea, StagingArea>();
            services.AddScoped<IPackageImporter, PackageImporter>();
            services.AddJobHandler<UnpackJobHandler>();

            foreach (var type in ClassifierCatalog.Types)
                services.AddSingleton(typeof(IFileClassifier), type);

            services.AddSingleton<IClassifierRegistry, ClassifierRegistry>();
            services.AddSingleton<IClassificationEngine, ClassificationEngine>();
            services.AddScoped<IProbeFactory, ProbeFactory>();
            services.AddScoped<IClassificationWriter, ClassificationWriter>();
            services.AddScoped<IClassificationReader, ClassificationReader>();
            services.AddScoped<IClassificationScheduler, ClassificationScheduler>();
            services.AddScoped<IEntryDiagnoser, EntryDiagnoser>();
            services.AddScoped<IJobInvalidator, JobInvalidator>();
            services.AddJobHandler<ClassifyJobHandler>();
        });

        return harness;
    }

    /// <summary>Stages an archive and queues its unpack job, exactly as the import page does.</summary>
    public async Task<string> StageAndEnqueueAsync(string archivePath)
    {
        await using var source = File.OpenRead(archivePath);
        var staged = await Staging.StageAsync(Path.GetFileName(archivePath), source);

        await Jobs.EnqueueAsync(UnpackJobHandler.JobKind, staged.Hash, staged);

        return staged.Hash;
    }

    /// <summary>Resolves a scoped service and uses it inside its own scope, as a request would.</summary>
    public async Task<T> WithScopeAsync<TService, T>(Func<TService, Task<T>> use)
        where TService : notnull
    {
        await using var scope = Jobs.Scope();
        return await use(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public async ValueTask DisposeAsync()
    {
        await Jobs.DisposeAsync();

        try
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // Temp debris only.
        }
    }
}
