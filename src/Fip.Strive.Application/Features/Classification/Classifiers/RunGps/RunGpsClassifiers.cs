using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Classifiers.RunGps;

/// <summary>
/// RunGPS's first CSV generation, semicolon-delimited with a trailing separator. Two header
/// variants shipped — the later one appends heart rate and sensor columns — and both put the
/// timestamp in column seven.
/// </summary>
public sealed class RunGpsCsvClassifier()
    : RunGpsCsvClassifierBase(
        DataSource.RunGpsCsvV1,
        7,
        [
            "type;latitude;longitude;speed;heading;height;distance;timestamp;",
            "type;latitude;longitude;speed;heading;height;distance;timestamp;heartRate;gpsDilution;temperature;cadence;",
        ]
    );

/// <summary>
/// The second generation, which swapped <c>height</c> for <c>altitude</c> and added slope and
/// ascent rate, pushing the timestamp to column nine.
/// </summary>
public sealed class RunGpsCsv2Classifier()
    : RunGpsCsvClassifierBase(
        DataSource.RunGpsCsvV2,
        9,
        [
            "type;latitude;longitude;speed;heading;altitude;slope;ascentRate;distance;timestamp;heartRate;gpsDilution;temperature;cadence;",
        ]
    );

/// <summary>
/// Shared shape: any of several exact headers, then a timestamp read out of a known column of the
/// first data row.
/// </summary>
/// <remarks>
/// The split drops empty entries, as the prototype's did, which matters because these rows end in
/// the delimiter — without it the trailing empty cell would shift nothing, but the prototype's
/// column index was chosen against the dropped-empties numbering and copying the index without the
/// behaviour would read the wrong cell.
/// </remarks>
public abstract class RunGpsCsvClassifierBase(
    DataSource source,
    int dateColumn,
    string[] headers,
    int version = 1
) : IFileClassifier
{
    public DataSource Source => source;

    public int Version => version;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        var lines = probe.TakeLines(2);

        if (lines is null)
            return ClassifierVerdict.Reject("Couldn't get two lines.");

        var header = lines[0].TrimStart('﻿');

        if (!headers.Contains(header, StringComparer.Ordinal))
            return ClassifierVerdict.Reject("Couldn't match header.");

        var cells = lines[1].Split(';', StringSplitOptions.RemoveEmptyEntries);

        if (
            dateColumn >= cells.Length
            || !ProbeDates.TryParse(cells[dateColumn], out var timestamp)
        )
            return ClassifierVerdict.Reject($"Couldn't read a date from column {dateColumn}.");

        return ClassifierVerdict.Match(DataSpan.Session, timestamp);
    }
}
