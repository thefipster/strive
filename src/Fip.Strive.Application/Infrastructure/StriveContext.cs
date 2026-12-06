using Fip.Strive.Application.Features.Catalog.Models;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Jobs.Models;
using Fip.Strive.Application.Infrastructure.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Fip.Strive.Application.Infrastructure;

public class StriveContext(DbContextOptions<StriveContext> options) : DbContext(options)
{
    public DbSet<CatalogEntry> CatalogEntries => Set<CatalogEntry>();

    public DbSet<ImportPackage> ImportPackages => Set<ImportPackage>();

    public DbSet<PackageFile> PackageFiles => Set<PackageFile>();

    public DbSet<Job> Jobs => Set<Job>();

    public DbSet<CatalogClassification> CatalogClassifications => Set<CatalogClassification>();

    public DbSet<ClassificationMatch> ClassificationMatches => Set<ClassificationMatch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Registered explicitly rather than by assembly scan: the scan would also have to load
        // the design-time factory, whose dependency is not shipped with the app.
        modelBuilder.ApplyConfiguration(new CatalogEntryConfiguration());
        modelBuilder.ApplyConfiguration(new ImportPackageConfiguration());
        modelBuilder.ApplyConfiguration(new PackageFileConfiguration());
        modelBuilder.ApplyConfiguration(new JobConfiguration());
        modelBuilder.ApplyConfiguration(new CatalogClassificationConfiguration());
        modelBuilder.ApplyConfiguration(new ClassificationMatchConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}
