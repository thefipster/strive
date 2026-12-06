using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Classifiers.Generic;

/// <summary>
/// A GPX track. The format carries its own timestamps, but these files came out of a hand-curated
/// collection whose directory names hold the date, and that is what the prototype read — so a
/// track whose directory does not follow the convention is still claimed, just without a date.
/// </summary>
public sealed class GenericGpxClassifier : IFileClassifier
{
    public DataSource Source => DataSource.Gpx;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe) => CollectionTrack.Classify(probe, "gpx");
}

/// <summary>A KML track, from the same collection.</summary>
public sealed class GenericKmlClassifier : IFileClassifier
{
    public DataSource Source => DataSource.Kml;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe) => CollectionTrack.Classify(probe, "kml");
}

/// <summary>
/// A GPSies CSV track: three columns, no header beyond them, and no timestamp anywhere in the
/// file — the collection directory is the only date there is.
/// </summary>
public sealed class GpsiesCsvClassifier : IFileClassifier
{
    private const string Header = "Latitude,Longitude,Elevation";

    public DataSource Source => DataSource.GpsiesCsv;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        var lines = probe.TakeLines(2);

        if (lines is null)
            return ClassifierVerdict.Reject("Couldn't get two lines.");

        if (Header != lines[0].TrimStart('﻿'))
            return ClassifierVerdict.Reject("Couldn't match header.");

        return CollectionTrack.Match(probe);
    }
}

/// <summary>Shared between the three collection formats: an XML root tag, then the folder date.</summary>
internal static class CollectionTrack
{
    internal static ClassifierVerdict Classify(FileProbe probe, string rootTag)
    {
        if (probe.XmlTags is not { } tags)
            return ClassifierVerdict.Reject("Couldn't find xml tags.");

        return tags.Contains(rootTag)
            ? Match(probe)
            : ClassifierVerdict.Reject($"Couldn't find {rootTag} tag.");
    }

    /// <summary>
    /// A missing or unconventional directory name is not a rejection. The prototype threw
    /// <c>DirectoryNotFoundException</c> here, which its orchestrator logged as an unexpected error
    /// and then swallowed into a non-match — so a track outside the collection layout silently
    /// became unclassified. It is claimed here, without a timestamp, and step 4 can read the
    /// times out of the track itself.
    /// </summary>
    internal static ClassifierVerdict Match(FileProbe probe)
    {
        foreach (var path in probe.Paths)
        {
            if (ProbeDates.TryFromCollectionPath(path, out var timestamp))
                return ClassifierVerdict.Match(DataSpan.Session, timestamp);
        }

        return ClassifierVerdict.Match(DataSpan.Session);
    }
}
