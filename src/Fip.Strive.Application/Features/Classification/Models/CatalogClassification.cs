using Fip.Strive.Application.Features.Catalog.Models;

namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>
/// What the classifier set made of one catalog entry. One row per entry, written whether or not
/// anything matched — which is the point: without a row for a miss there is no way to tell an
/// entry nothing recognises from an entry nothing has looked at yet, and the unknown queue needs
/// exactly that distinction.
/// </summary>
public class CatalogClassification
{
    /// <summary>Content hash of the entry this is about. Primary key, and a foreign key into the
    /// catalog — classification has no identity of its own.</summary>
    public required string Hash { get; set; }

    public ClassificationConfidence Confidence { get; set; }

    /// <summary>How many classifiers claimed the entry. Zero or above one is what
    /// <see cref="Confidence"/> summarises; the number itself is kept for the ambiguous queue.</summary>
    public int MatchCount { get; set; }

    /// <summary>The single match's source, when there is exactly one. Null otherwise — an
    /// ambiguous entry deliberately has no winner here.</summary>
    public DataSource? Source { get; set; }

    /// <summary>
    /// The single match's timestamp, denormalised so the catalog browser can show and sort by it
    /// without joining. A wall-clock reading with no zone; see <see cref="ProbeDates"/>.
    /// </summary>
    public DateTime? Timestamp { get; set; }

    public DataSpan Span { get; set; }

    /// <summary>
    /// The classifier set as it stood when this ran — see
    /// <see cref="Services.Contracts.IClassifierRegistry.Fingerprint"/>. The invalidation sweep
    /// compares it against the current one to find entries decided by a set that no longer exists.
    /// </summary>
    public required string SetFingerprint { get; set; }

    public required DateTimeOffset ClassifiedUtc { get; set; }

    public CatalogEntry? Entry { get; set; }

    public ICollection<ClassificationMatch> Matches { get; set; } = [];
}
