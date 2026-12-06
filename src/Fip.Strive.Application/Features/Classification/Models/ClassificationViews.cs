namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>
/// One row of the coverage matrix: a source, the classifier that recognises it if any, and how
/// much of the catalog it has actually claimed.
/// </summary>
/// <param name="ClassifierId">
/// Null for a source no classifier handles. Those rows are the reason this page exists — a gap is
/// only obvious if it is listed.
/// </param>
/// <param name="ExtractorId">
/// Always null until step 4 registers readers. Carried now so the matrix does not have to change
/// shape when it does.
/// </param>
public sealed record CoverageRow(
    DataSource Source,
    string? ClassifierId,
    int? ClassifierVersion,
    string? ExtractorId,
    int EntryCount,
    DateTime? EarliestTimestamp,
    DateTime? LatestTimestamp
)
{
    public bool HasClassifier => ClassifierId is not null;
}

/// <param name="Unclassified">
/// Entries with no classification row at all — never looked at, as opposed to looked at and not
/// recognised. The two are different problems and the page says which it is.
/// </param>
public sealed record ClassificationTotals(
    int Entries,
    int Confident,
    int Ambiguous,
    int Unknown,
    int Unclassified
)
{
    public int Classified => Confident + Ambiguous + Unknown;
}

/// <summary>
/// What the unknown queue is being asked for. An enum rather than a confidence plus a flag,
/// because two of the four choices are not confidences: "everything not confident" is a negation
/// and "not looked at yet" has no classification row to carry one, and expressing those as a
/// nullable confidence beside a boolean made two of the four combinations meaningless.
/// </summary>
public enum PendingFilter
{
    /// <summary>Unknown, ambiguous and never-looked-at together. The queue's default reading.</summary>
    NotConfident,

    Unknown,

    Ambiguous,

    /// <summary>No classification row at all.</summary>
    Unclassified,
}

/// <summary>An entry in the unknown/ambiguous queue.</summary>
public sealed record PendingEntryRow(
    string Hash,
    long SizeBytes,
    DateTimeOffset FirstSeenUtc,
    ClassificationConfidence? Confidence,
    int MatchCount,
    int OccurrenceCount,
    string? FirstPath
);

/// <summary>
/// The live diagnostic behind "why is this unknown": every classifier's verdict on one entry,
/// recomputed now rather than read from a table of rejections nobody would keep.
/// </summary>
public sealed record EntryDiagnosis(
    string Hash,
    IReadOnlyList<string> Paths,
    bool IsText,
    int HeadBytes,
    string? HeadText,
    ClassificationConfidence Confidence,
    IReadOnlyList<DiagnosisRow> Rows
);

public sealed record DiagnosisRow(
    DataSource Source,
    string ClassifierId,
    int Version,
    bool IsMatch,
    string? Rejection,
    DateTime? Timestamp,
    DataSpan Span
);
