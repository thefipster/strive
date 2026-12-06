using Fip.Strive.Application.Features.Catalog.Models;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Fip.Strive.Application.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Fip.Strive.Application.Features.Classification.Services;

public sealed class ClassificationReader(StriveContext context, IClassifierRegistry registry)
    : IClassificationReader
{
    public async Task<ClassificationTotals> GetTotalsAsync(
        CancellationToken cancellationToken = default
    )
    {
        var entries = await context.CatalogEntries.CountAsync(cancellationToken);

        var byConfidence = await context
            .CatalogClassifications.AsNoTracking()
            .GroupBy(classification => classification.Confidence)
            .Select(group => new { Confidence = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Confidence, row => row.Count, cancellationToken);

        var confident = byConfidence.GetValueOrDefault(ClassificationConfidence.Confident);
        var ambiguous = byConfidence.GetValueOrDefault(ClassificationConfidence.Ambiguous);
        var unknown = byConfidence.GetValueOrDefault(ClassificationConfidence.Unknown);

        return new ClassificationTotals(
            entries,
            confident,
            ambiguous,
            unknown,
            // Derived rather than counted: a left-join count over the whole catalog to learn a
            // number three sums already determine would be the most expensive query on the page.
            Math.Max(0, entries - (confident + ambiguous + unknown))
        );
    }

    /// <summary>
    /// Counts <em>confidently</em> classified entries per source. An ambiguous entry has no single
    /// source to count against and belongs to the queue that exists for it, not to a coverage
    /// figure that would then double-count it.
    /// </summary>
    public async Task<IReadOnlyList<CoverageRow>> GetCoverageAsync(
        CancellationToken cancellationToken = default
    )
    {
        var counts = await context
            .CatalogClassifications.AsNoTracking()
            .Where(classification =>
                classification.Confidence == ClassificationConfidence.Confident
                && classification.Source != null
            )
            .GroupBy(classification => classification.Source!.Value)
            .Select(group => new
            {
                Source = group.Key,
                Count = group.Count(),
                Earliest = group.Min(classification => classification.Timestamp),
                Latest = group.Max(classification => classification.Timestamp),
            })
            .ToListAsync(cancellationToken);

        var bySource = counts.ToDictionary(row => row.Source);

        // Every source the enum names, not only the ones with a classifier or with entries. A gap
        // is only obvious if it has a row of its own saying so.
        var sources = Enum.GetValues<DataSource>().Where(source => source != DataSource.None);

        var classifiers = registry.All.ToDictionary(descriptor => descriptor.Source);

        return sources
            .Select(source =>
            {
                classifiers.TryGetValue(source, out var classifier);
                bySource.TryGetValue(source, out var count);

                return new CoverageRow(
                    source,
                    classifier?.ClassifierId,
                    classifier?.Version,
                    // Step 4 fills this in. Carried now so the matrix does not change shape then.
                    ExtractorId: null,
                    count?.Count ?? 0,
                    count?.Earliest,
                    count?.Latest
                );
            })
            .ToList();
    }

    public async Task<Page<PendingEntryRow>> GetPendingAsync(
        int skip,
        int take,
        PendingFilter filter = PendingFilter.NotConfident,
        CancellationToken cancellationToken = default
    )
    {
        var query = Pending(filter);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            // Largest first: a big unrecognised file is usually a whole format nobody has written
            // a classifier for, where a small one is as likely to be a stray readme.
            .OrderByDescending(entry => entry.SizeBytes)
            .ThenBy(entry => entry.Hash)
            .Skip(skip)
            .Take(take)
            .Select(entry => new PendingEntryRow(
                entry.Hash,
                entry.SizeBytes,
                entry.FirstSeenUtc,
                entry.Classification!.Confidence,
                entry.Classification.MatchCount,
                entry.Occurrences.Count,
                entry
                    .Occurrences.OrderBy(occurrence => occurrence.PathInArchive)
                    .Select(occurrence => occurrence.PathInArchive)
                    .FirstOrDefault()
            ))
            .ToListAsync(cancellationToken);

        return new Page<PendingEntryRow>(items, totalCount);
    }

    /// <summary>
    /// Filtered in the query, never after it: paging over a set the caller then narrows would give
    /// short pages and a total that disagrees with them.
    /// </summary>
    private IQueryable<CatalogEntry> Pending(PendingFilter filter)
    {
        var entries = context.CatalogEntries.AsNoTracking();

        return filter switch
        {
            PendingFilter.Unknown => entries.Where(entry =>
                entry.Classification != null
                && entry.Classification.Confidence == ClassificationConfidence.Unknown
            ),
            PendingFilter.Ambiguous => entries.Where(entry =>
                entry.Classification != null
                && entry.Classification.Confidence == ClassificationConfidence.Ambiguous
            ),
            PendingFilter.Unclassified => entries.Where(entry => entry.Classification == null),
            _ => entries.Where(entry =>
                entry.Classification == null
                || entry.Classification.Confidence != ClassificationConfidence.Confident
            ),
        };
    }
}
