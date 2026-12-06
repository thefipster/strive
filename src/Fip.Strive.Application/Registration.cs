using Fip.Strive.Application.Features.Catalog.Services;
using Fip.Strive.Application.Features.Catalog.Services.Contracts;
using Fip.Strive.Application.Features.Classification.Services;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Fip.Strive.Application.Features.Import.Services;
using Fip.Strive.Application.Features.Import.Services.Contracts;
using Fip.Strive.Application.Features.Jobs;
using Fip.Strive.Application.Features.Jobs.Services;
using Fip.Strive.Application.Features.Jobs.Services.Contracts;
using Fip.Strive.Application.Features.Storage;
using Fip.Strive.Application.Features.Storage.Services;
using Fip.Strive.Application.Features.Storage.Services.Contracts;
using Fip.Strive.Application.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Fip.Strive.Application;

/// <summary>
/// Composition root for the application layer.
/// </summary>
public static class Registration
{
    /// <param name="basePath">
    /// What a relative <see cref="StorageOptions.DataDirectory"/> resolves against — the host's
    /// content root in the app, a temp directory in tests.
    /// </param>
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration,
        string basePath
    )
    {
        services.AddPersistence(configuration);
        services.AddStorage(configuration, basePath);
        services.AddCatalog();
        services.AddClassification();
        services.AddJobs(configuration);

        services.TryAddTimeProvider();

        return services;
    }

    private static void AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var connectionString = configuration.GetConnectionString(DatabaseName);

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                $"Connection string '{DatabaseName}' is missing. In development the Aspire AppHost "
                    + "supplies it; in a container set ConnectionStrings__strive."
            );

        services.AddDbContext<StriveContext>(options => options.UseNpgsql(connectionString));
    }

    private static void AddStorage(
        this IServiceCollection services,
        IConfiguration configuration,
        string basePath
    )
    {
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));

        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<StorageOptions>>().Value;

            // GetFullPath ignores basePath when DataDirectory is already absolute, which is
            // exactly the relative-or-absolute contract the option documents.
            var paths = new StoragePaths(Path.GetFullPath(options.DataDirectory, basePath));
            paths.EnsureCreated();
            return paths;
        });

        services.AddSingleton<IBlobStore, BlobStore>();
        services.AddSingleton<IStagingArea, StagingArea>();
    }

    private static void AddCatalog(this IServiceCollection services)
    {
        services.AddScoped<ICatalogReader, CatalogReader>();
        services.AddScoped<IPackageImporter, PackageImporter>();

        // Scoped, because it depends on the scoped importer. The registry keeps only its identity;
        // the runner resolves the instance it executes from the job's own scope.
        services.AddJobHandler<UnpackJobHandler>();
    }

    /// <summary>
    /// Classifiers are registered as singletons: one holds its header or property set and nothing
    /// else, so a single instance serves every job and the engine that iterates them can be a
    /// singleton too. Which types those are is <see cref="ClassifierCatalog"/>'s business.
    /// </summary>
    private static void AddClassification(this IServiceCollection services)
    {
        foreach (var type in ClassifierCatalog.Types)
            services.AddSingleton(typeof(IFileClassifier), type);

        services.AddSingleton<IClassifierRegistry, ClassifierRegistry>();
        services.AddSingleton<IClassificationEngine, ClassificationEngine>();

        services.AddScoped<IProbeFactory, ProbeFactory>();
        services.AddScoped<IClassificationWriter, ClassificationWriter>();
        services.AddScoped<IClassificationReader, ClassificationReader>();
        services.AddScoped<IClassificationScheduler, ClassificationScheduler>();
        services.AddScoped<IEntryDiagnoser, EntryDiagnoser>();

        services.AddJobHandler<ClassifyJobHandler>();

        services.AddHostedService<ClassificationStartup>();
    }

    private static void AddJobs(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JobOptions>(configuration.GetSection(JobOptions.SectionName));

        // The signal and the notifier are the two things every scope shares.
        services.AddSingleton<JobSignal>();
        services.AddSingleton<IJobNotifier, JobNotifier>();

        // Composed from the identities AddJobHandler registered, so building it constructs no
        // handler — which it must not, since a handler may depend on this registry by way of the
        // queue it feeds.
        services.AddSingleton<IJobRegistry, JobRegistry>();

        services.AddScoped<IJobQueue, JobQueue>();
        services.AddScoped<IJobStore, JobStore>();
        services.AddScoped<IJobInvalidator, JobInvalidator>();
        services.AddScoped<IJobReader, JobReader>();

        services.AddHostedService<JobRunner>();
    }

    /// <summary>
    /// Registers a job handler and the identity the registry knows it by — both together, because
    /// a registry that read the identity off the handler could not be built at all once a handler
    /// depends on the queue. <see cref="IJobComponentSource"/> carries the why.
    /// </summary>
    /// <remarks>
    /// Scoped handler, singleton identity. The handler is resolved from the job's own scope by the
    /// runner; the identity is a value and outlives every scope.
    /// </remarks>
    public static IServiceCollection AddJobHandler<THandler>(this IServiceCollection services)
        where THandler : class, IJobHandler, IJobComponentSource
    {
        services.AddScoped<IJobHandler, THandler>();
        services.AddSingleton(THandler.Component);

        return services;
    }

    private static void TryAddTimeProvider(this IServiceCollection services)
    {
        if (services.All(descriptor => descriptor.ServiceType != typeof(TimeProvider)))
            services.AddSingleton(TimeProvider.System);
    }

    /// <summary>Connection string name, shared with the Aspire AppHost's database resource.</summary>
    public const string DatabaseName = "strive";
}
