using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Classifiers.Base;

/// <summary>
/// Polar Flow's "generic period" blobs: one JSON shape carrying a numeric <c>type</c>
/// discriminator, a payload property per type, and epoch seconds for the day it covers. Four of
/// them in the set, identical but for the type number and the payload property.
/// </summary>
public abstract class PolarGenericPeriodClassifier(
    DataSource source,
    string type,
    string payloadProperty,
    int version = 1
) : IFileClassifier
{
    private readonly HashSet<string> _required = new(StringComparer.OrdinalIgnoreCase)
    {
        "meta",
        "id",
        "startTimeSeconds",
        "restOfBytes",
        "type",
        payloadProperty,
    };

    public DataSource Source => source;

    public int Version => version;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.JsonValues is not { } values)
            return ClassifierVerdict.Reject("Couldn't find valid json.");

        if (!_required.IsSubsetOf(values.Keys))
            return ClassifierVerdict.Reject("Couldn't find required properties.");

        // The payload property alone is not enough: every one of these carries all of them in its
        // schema, and the type number is what says which is populated.
        if (values["type"] != type)
            return ClassifierVerdict.Reject($"Couldn't match type {type}");

        if (!ProbeDates.TryFromEpochSeconds(values["startTimeSeconds"], out var timestamp))
            return ClassifierVerdict.Reject("Couldn't find date value.");

        return ClassifierVerdict.Match(DataSpan.Day, timestamp);
    }
}
