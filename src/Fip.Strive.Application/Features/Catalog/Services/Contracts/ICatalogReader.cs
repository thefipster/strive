using Fip.Strive.Application.Features.Catalog.Models;
using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Catalog.Services.Contracts;

public interface ICatalogReader
{
    Task<CatalogSummary> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PackageRow>> GetPackagesAsync(CancellationToken cancellationToken = default);

    /// <param name="confidence">
    /// Restricts to entries the classifier set reached this conclusion about. Combined with
    /// <paramref name="unclassifiedOnly"/> it is ignored — "never looked at" is not a confidence.
    /// </param>
    /// <param name="source">Restricts to entries confidently classified as this source.</param>
    Task<Page<CatalogEntryRow>> GetEntriesAsync(
        int skip,
        int take,
        string? search = null,
        ClassificationConfidence? confidence = null,
        DataSource? source = null,
        bool unclassifiedOnly = false,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<OccurrenceRow>> GetOccurrencesAsync(
        string hash,
        CancellationToken cancellationToken = default
    );
}
