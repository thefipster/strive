namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>
/// One classifier claiming one entry, with the version that claimed it. Rejections are not stored:
/// at sixty-odd classifiers over a catalog of hundreds of thousands of entries that is tens of
/// millions of rows saying "no", and the engine reproduces any single entry's rejections on demand
/// for the diagnostic view.
/// </summary>
public class ClassificationMatch
{
    public required string Hash { get; set; }

    /// <summary>The component that produced this — the classifier's stable id, not its source, so
    /// provenance still names the right thing if a source ever gains a second classifier.</summary>
    public required string ClassifierId { get; set; }

    /// <summary>Half of the <c>(classifierId, version)</c> provenance the roadmap asks for; the
    /// other half is <see cref="ClassifierId"/>. A bump here is what makes this row stale.</summary>
    public int ClassifierVersion { get; set; }

    public DataSource Source { get; set; }

    public DateTime? Timestamp { get; set; }

    public DataSpan Span { get; set; }

    public CatalogClassification? Classification { get; set; }
}
