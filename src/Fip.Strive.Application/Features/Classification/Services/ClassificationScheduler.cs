using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Fip.Strive.Application.Features.Jobs.Services.Contracts;
using Fip.Strive.Application.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Fip.Strive.Application.Features.Classification.Services;

public sealed class ClassificationScheduler(
    StriveContext context,
    IJobQueue queue,
    IJobInvalidator invalidator,
    IClassifierRegistry registry,
    ILogger<ClassificationScheduler> logger
) : IClassificationScheduler
{
    /// <summary>
    /// Hashes read per round-trip. Matches the enqueue batch so one read feeds one statement.
    /// </summary>
    private const int PageSize = 5_000;

    public Task<int> QueueUnclassifiedAsync(CancellationToken cancellationToken = default) =>
        QueuePagesAsync(
            cursor => Page(After(cursor).Where(entry => entry.Classification == null)),
            "unclassified entries",
            cancellationToken
        );

    public Task<int> QueueForPackageAsync(
        Guid packageId,
        CancellationToken cancellationToken = default
    ) =>
        QueuePagesAsync(
            cursor =>
                Page(
                    After(cursor)
                        .Where(entry => entry.Classification == null)
                        .Where(entry =>
                            entry.Occurrences.Any(occurrence => occurrence.PackageId == packageId)
                        )
                ),
            $"package {packageId}",
            cancellationToken
        );

    public Task<int> QueueAllAsync(CancellationToken cancellationToken = default) =>
        QueuePagesAsync(cursor => Page(After(cursor)), "every entry", cancellationToken);

    public async Task<int> SweepStaleAsync(CancellationToken cancellationToken = default)
    {
        var affected = 0;

        // The versions actually stored, which is a handful of rows however large the catalog: at
        // most one per classifier, plus one more for each version that has not been swept yet.
        var stored = await context
            .ClassificationMatches.AsNoTracking()
            .Select(match => new { match.ClassifierId, match.ClassifierVersion })
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (
            var id in stored.Select(pair => pair.ClassifierId).Distinct(StringComparer.Ordinal)
        )
        {
            var current = registry.Find(id);

            // Swept one classifier at a time, each as a single statement with a simple predicate.
            // A combined query would need a (id, version) tuple comparison, which is the kind of
            // thing that silently stops translating; this is at most sixty trivial statements and
            // in practice one or two, because only a changed classifier has anything to sweep.
            var keys = current is null
                // De-registered. Its claims cannot be reproduced, so every entry it decided
                // has to be looked at again by the set that exists now.
                ? Matches(id).Select(match => match.Hash)
                : Matches(id)
                    .Where(match => match.ClassifierVersion != current.Version)
                    .Select(match => match.Hash);

            var marked = await invalidator.MarkStaleAsync(
                ClassifyJobHandler.JobKind,
                keys,
                cancellationToken
            );

            if (marked > 0)
                logger.LogInformation(
                    "Classifier {ClassifierId} moved to {Version}; marked {Count} units stale",
                    id,
                    current?.Version,
                    marked
                );

            affected += marked;
        }

        affected += await SweepUnrecognisedAsync(cancellationToken);

        return affected;
    }

    /// <summary>
    /// Re-queues every entry the classifier set did not confidently claim, as long as it was
    /// decided by an older set. This is how a newly written classifier reaches the files that were
    /// waiting in the unknown queue for it — they carry no match row, so nothing else would.
    /// </summary>
    private async Task<int> SweepUnrecognisedAsync(CancellationToken cancellationToken)
    {
        var keys = context
            .CatalogClassifications.Where(classification =>
                classification.SetFingerprint != registry.Fingerprint
                && classification.Confidence != ClassificationConfidence.Confident
            )
            .Select(classification => classification.Hash);

        var marked = await invalidator.MarkStaleAsync(
            ClassifyJobHandler.JobKind,
            keys,
            cancellationToken
        );

        if (marked > 0)
            logger.LogInformation(
                "The classifier set changed to {Fingerprint}; marked {Count} unrecognised units stale",
                registry.Fingerprint,
                marked
            );

        return marked;
    }

    private IQueryable<ClassificationMatch> Matches(string classifierId) =>
        context.ClassificationMatches.Where(match => match.ClassifierId == classifierId);

    /// <summary>
    /// Keyset pagination on the hash, which is the primary key. Offset paging would re-scan from
    /// the start on every page, and over a catalog of hundreds of thousands of entries that turns
    /// a linear queue into a quadratic one.
    /// </summary>
    private IQueryable<Catalog.Models.CatalogEntry> After(string? cursor) =>
        context
            .CatalogEntries.AsNoTracking()
            .Where(entry => cursor == null || string.Compare(entry.Hash, cursor) > 0);

    /// <summary>
    /// Orders and limits <em>after</em> the caller's filter, which is the whole point of taking the
    /// filtered query rather than a page of entries to filter: limiting first would hand back a
    /// page that the filter could empty, and an empty page is how the loop knows to stop.
    /// </summary>
    private static IQueryable<string> Page(IQueryable<Catalog.Models.CatalogEntry> entries) =>
        entries.OrderBy(entry => entry.Hash).Take(PageSize).Select(entry => entry.Hash);

    private async Task<int> QueuePagesAsync(
        Func<string?, IQueryable<string>> page,
        string what,
        CancellationToken cancellationToken
    )
    {
        var queued = 0;
        string? cursor = null;

        while (true)
        {
            var batch = await page(cursor).ToListAsync(cancellationToken);

            if (batch.Count == 0)
                break;

            queued += await queue.EnqueueManyAsync(
                ClassifyJobHandler.JobKind,
                batch,
                cancellationToken
            );

            // The last hash of the page, which is also the largest: the query orders by it.
            cursor = batch[^1];

            if (batch.Count < PageSize)
                break;
        }

        if (queued > 0)
            logger.LogInformation("Queued {Count} classification units for {What}", queued, what);

        return queued;
    }
}
