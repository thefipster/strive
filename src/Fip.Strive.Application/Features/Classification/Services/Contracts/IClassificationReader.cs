using Fip.Strive.Application.Features.Catalog.Models;
using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Services.Contracts;

public interface IClassificationReader
{
    Task<ClassificationTotals> GetTotalsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The coverage matrix: one row per source the registry knows about or the catalog has seen,
    /// including sources with no classifier at all.
    /// </summary>
    Task<IReadOnlyList<CoverageRow>> GetCoverageAsync(
        CancellationToken cancellationToken = default
    );

    /// <summary>The queue of entries that are not confidently classified.</summary>
    Task<Page<PendingEntryRow>> GetPendingAsync(
        int skip,
        int take,
        PendingFilter filter = PendingFilter.NotConfident,
        CancellationToken cancellationToken = default
    );
}
