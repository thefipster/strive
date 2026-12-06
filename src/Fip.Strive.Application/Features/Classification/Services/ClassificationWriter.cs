using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Fip.Strive.Application.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Fip.Strive.Application.Features.Classification.Services;

public sealed class ClassificationWriter(StriveContext context, TimeProvider timeProvider)
    : IClassificationWriter
{
    public async Task SaveAsync(
        ClassificationReport report,
        CancellationToken cancellationToken = default
    )
    {
        var winner = report.Winner;

        // The delete and the writes together, so a re-run is never observable as an entry whose
        // old matches have gone and whose new ones have not arrived.
        await using var transaction = await context.Database.BeginTransactionAsync(
            cancellationToken
        );

        // Replaced wholesale rather than merged. A classifier that has been de-registered since
        // the last run contributes no row to this report, and merging would leave its claim on the
        // entry for good.
        await context
            .ClassificationMatches.Where(match => match.Hash == report.Hash)
            .ExecuteDeleteAsync(cancellationToken);

        var existing = await context.CatalogClassifications.FirstOrDefaultAsync(
            classification => classification.Hash == report.Hash,
            cancellationToken
        );

        if (existing is null)
        {
            existing = new CatalogClassification
            {
                Hash = report.Hash,
                SetFingerprint = report.SetFingerprint,
                ClassifiedUtc = timeProvider.GetUtcNow(),
            };

            context.CatalogClassifications.Add(existing);
        }

        existing.Confidence = report.Confidence;
        existing.MatchCount = report.Matches.Count;
        existing.Source = winner?.Classifier.Source;
        existing.Timestamp = winner?.Verdict.Timestamp;
        existing.Span = winner?.Verdict.Span ?? DataSpan.Unknown;
        existing.SetFingerprint = report.SetFingerprint;
        existing.ClassifiedUtc = timeProvider.GetUtcNow();

        context.ClassificationMatches.AddRange(
            report.Matches.Select(match => new ClassificationMatch
            {
                Hash = report.Hash,
                ClassifierId = match.Classifier.ClassifierId,
                ClassifierVersion = match.Classifier.Version,
                Source = match.Classifier.Source,
                Timestamp = match.Verdict.Timestamp,
                Span = match.Verdict.Span,
            })
        );

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        // The entity was attached by this call and the context is reused across the handler's
        // other work; leaving it tracked would make the next entry's read see a stale graph.
        context.ChangeTracker.Clear();
    }
}
