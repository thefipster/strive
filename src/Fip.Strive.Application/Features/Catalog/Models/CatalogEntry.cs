using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Catalog.Models;

/// <summary>
/// One unique blob in the L0 raw layer. Identity is the SHA-256 of the bytes, so the same file
/// appearing under many paths in many packages stays a single entry.
/// </summary>
public class CatalogEntry
{
    /// <summary>Lowercase hex SHA-256 of the file bytes.</summary>
    public required string Hash { get; set; }

    public required long SizeBytes { get; set; }

    /// <summary>When this content was first seen, in any package.</summary>
    public required DateTimeOffset FirstSeenUtc { get; set; }

    public ICollection<PackageFile> Occurrences { get; set; } = [];

    /// <summary>
    /// What the classifier set made of this entry, or null while nothing has looked at it yet.
    /// </summary>
    /// <remarks>
    /// The navigation points out of the catalog and into the classification feature rather than
    /// the other way round, which is the direction the dependency already runs: classification is
    /// about catalog entries and the catalog knows nothing about vendors. It is here because
    /// "every catalog entry gets classified" is a fact about an entry, and because the catalog
    /// browser filters on it — a left join written by hand in every one of those queries would be
    /// the same coupling with more code.
    /// </remarks>
    public CatalogClassification? Classification { get; set; }
}
