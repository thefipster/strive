namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>
/// One classifier's answer about one probe: this is mine, with this timestamp and span, or it is
/// not mine, for this reason.
/// </summary>
/// <remarks>
/// The prototype signalled "not mine" by throwing, and the orchestrator caught one exception per
/// classifier per file. With the whole set run over every catalog entry that is sixty-odd throws
/// per entry across the catalog, for an outcome that is not exceptional but the overwhelmingly
/// common one — and it makes a debugger stopping on thrown exceptions useless while classifying.
/// The control flow is a return value here; the rejection reasons are the prototype's own strings,
/// which is what keeps a side-by-side comparison of the two meaningful.
/// </remarks>
public readonly record struct ClassifierVerdict
{
    private ClassifierVerdict(bool isMatch, DateTime? timestamp, DataSpan span, string? rejection)
    {
        IsMatch = isMatch;
        Timestamp = timestamp;
        Span = span;
        Rejection = rejection;
    }

    public bool IsMatch { get; }

    /// <summary>
    /// The file's own wall-clock timestamp, where it has one. Null for <see cref="DataSpan.Multi"/>
    /// — a file covering months has no single moment — and null on a rejection.
    /// </summary>
    public DateTime? Timestamp { get; }

    public DataSpan Span { get; }

    /// <summary>Why the classifier declined, for the diagnostic view. Null on a match.</summary>
    public string? Rejection { get; }

    /// <summary>
    /// A match. A <see cref="DataSpan.Multi"/> file may still carry a timestamp — Polar's nightly
    /// files are labelled multi-day and name the night they are about — so the span does not
    /// suppress it here. The declarative bases drop it for multi-day files themselves, which is
    /// what the prototype did, classifier for classifier.
    /// </summary>
    public static ClassifierVerdict Match(DataSpan span, DateTime? timestamp = null) =>
        new(isMatch: true, timestamp: Normalize(timestamp), span: span, rejection: null);

    public static ClassifierVerdict Reject(string reason) =>
        new(isMatch: false, timestamp: null, span: DataSpan.Unknown, rejection: reason);

    /// <summary>
    /// Flattens any kind to <see cref="DateTimeKind.Unspecified"/> without shifting the clock.
    /// These are wall-clock readings of what the vendor wrote (see <see cref="ProbeDates"/>), and
    /// the column they land in is <c>timestamp</c>, which Npgsql will not write a kinded value to.
    /// </summary>
    private static DateTime? Normalize(DateTime? timestamp) =>
        timestamp is { } value ? DateTime.SpecifyKind(value, DateTimeKind.Unspecified) : null;
}
