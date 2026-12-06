using System.Text;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Services;

public sealed class EntryDiagnoser(IProbeFactory probes, IClassificationEngine engine)
    : IEntryDiagnoser
{
    /// <summary>
    /// How much of the head to show. Enough to see a header line or the opening of a JSON object —
    /// which is all a classifier looks at — without putting a page of someone's data on screen.
    /// </summary>
    private const int PreviewBytes = 1024;

    public async Task<EntryDiagnosis?> DiagnoseAsync(
        string hash,
        CancellationToken cancellationToken = default
    )
    {
        var probe = await probes.CreateAsync(hash, cancellationToken);

        if (probe is null)
            return null;

        var report = engine.Classify(probe);

        var rows = report
            .Outcomes.Select(outcome => new DiagnosisRow(
                outcome.Classifier.Source,
                outcome.Classifier.ClassifierId,
                outcome.Classifier.Version,
                outcome.Verdict.IsMatch,
                outcome.Verdict.Rejection,
                outcome.Verdict.Timestamp,
                outcome.Verdict.Span
            ))
            // Matches first, then by source, so the answer is at the top whether there is one or
            // not and the rest reads in a stable order.
            .OrderByDescending(row => row.IsMatch)
            .ThenBy(row => row.Source)
            .ToList();

        return new EntryDiagnosis(
            hash,
            probe.Paths,
            probe.IsText,
            probe.Bytes.Length,
            Preview(probe),
            report.Confidence,
            rows
        );
    }

    /// <summary>
    /// Null for a binary file. Showing the mojibake of a decoded FIT file would suggest the probe
    /// saw text when its own test says it did not.
    /// </summary>
    private static string? Preview(FileProbe probe)
    {
        if (!probe.IsText || probe.Text is null)
            return null;

        var text = probe.Text;

        return text.Length <= PreviewBytes
            ? text
            : string.Concat(text.AsSpan(0, PreviewBytes), "…");
    }
}
