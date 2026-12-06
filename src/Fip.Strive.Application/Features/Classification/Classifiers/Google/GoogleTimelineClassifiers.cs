using Fip.Strive.Application.Features.Classification.Classifiers.Base;
using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Classifiers.Google;

/// <summary>The Takeout location history, in the shape Google exported until the 2024 rework.</summary>
public sealed class GoogleTimelineClassifier()
    : JsonClassifier(
        DataSource.GoogleTimeline,
        DataSpan.Multi,
        ["locations", "timestampMs", "latitudeE7", "longitudeE7"]
    );

/// <summary>The on-device timeline export that replaced it, with semantic segments.</summary>
public sealed class GoogleTimelineDeviceClassifier()
    : JsonClassifier(
        DataSource.GoogleTimelineDevice,
        DataSpan.Multi,
        ["semanticSegments", "startTime", "endTime", "timelinePath"],
        "startTime"
    );
