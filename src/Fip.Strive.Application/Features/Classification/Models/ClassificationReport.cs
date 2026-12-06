namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>One classifier's verdict on a probe, with the classifier it came from.</summary>
public sealed record ClassifierOutcome(ClassifierDescriptor Classifier, ClassifierVerdict Verdict);

/// <summary>
/// Every classifier's verdict on one entry. Persisted in reduced form — only the matches and the
/// confidence survive — but returned whole so the diagnostic view can show why an unknown entry is
/// unknown without that costing a table.
/// </summary>
public sealed record ClassificationReport(
    string Hash,
    string SetFingerprint,
    IReadOnlyList<ClassifierOutcome> Outcomes
)
{
    public IReadOnlyList<ClassifierOutcome> Matches { get; } =
        Outcomes.Where(outcome => outcome.Verdict.IsMatch).ToArray();

    public ClassificationConfidence Confidence =>
        Matches.Count switch
        {
            0 => ClassificationConfidence.Unknown,
            1 => ClassificationConfidence.Confident,
            _ => ClassificationConfidence.Ambiguous,
        };

    /// <summary>The one match, when the entry is <see cref="ClassificationConfidence.Confident"/>.</summary>
    public ClassifierOutcome? Winner =>
        Confidence == ClassificationConfidence.Confident ? Matches[0] : null;
}
