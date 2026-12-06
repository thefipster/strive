using System.Text;
using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.UnitTests.Classification;

/// <param name="Path">
/// The path inside an archive. Load-bearing for the handful of classifiers that read one — the
/// Fitbit heart-rate roll-up and the hand-curated track collection.
/// </param>
/// <param name="Timestamp">
/// What the classifier should read off the sample, or null where the format has no timestamp for
/// it to read. Written as the wall clock the sample states, with no zone shift.
/// </param>
public sealed record CorpusCase(
    DataSource Source,
    string Path,
    string Content,
    DataSpan Span,
    DateTime? Timestamp = null
)
{
    /// <summary>The sample as the probe factory would hand it over: bytes, truncated to the head.</summary>
    public FileProbe Probe(string? path = null)
    {
        var bytes = new UTF8Encoding(false).GetBytes(Content);
        var head = bytes.AsMemory(0, Math.Min(FileProbe.HeadBytes, bytes.Length));

        return new FileProbe(Hash, head, [path ?? Path]);
    }

    /// <summary>Stands in for a content hash; nothing under test reads it as one.</summary>
    public string Hash => Source.ToString().ToLowerInvariant();

    public override string ToString() => Source.ToString();
}
