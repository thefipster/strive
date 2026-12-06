using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Classifiers.Base;

/// <summary>
/// Recognises a JSON export by the set of properties present in its head, and optionally reads a
/// date out of one of them.
/// </summary>
/// <remarks>
/// A missing or unparseable date property is <em>not</em> a rejection, matching the prototype: it
/// left the date at its default and still claimed the file. Several of these exports genuinely
/// have an empty date on some records, and refusing the file over it would push a recognisable
/// format into the unknown queue.
/// </remarks>
public abstract class JsonClassifier(
    DataSource source,
    DataSpan span,
    IReadOnlyCollection<string> required,
    string? dateProperty = null,
    int version = 1
) : IFileClassifier
{
    private readonly HashSet<string> _required = required.ToHashSet(
        StringComparer.OrdinalIgnoreCase
    );

    public DataSource Source => source;

    public int Version => version;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.JsonValues is not { } values)
            return ClassifierVerdict.Reject("Couldn't find valid json.");

        if (!_required.IsSubsetOf(values.Keys))
            return ClassifierVerdict.Reject("Couldn't find required properties.");

        if (dateProperty is null)
            return ClassifierVerdict.Match(span);

        if (span == DataSpan.Multi)
            return ClassifierVerdict.Match(span);

        values.TryGetValue(dateProperty, out var written);

        return ClassifierVerdict.Match(
            span,
            ProbeDates.TryParse(written, out var timestamp) ? timestamp : null
        );
    }
}
