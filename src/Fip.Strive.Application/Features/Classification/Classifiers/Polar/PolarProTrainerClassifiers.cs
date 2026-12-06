using System.Globalization;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Classifiers.Polar;

/// <summary>
/// Polar ProTrainer's HRM file: an INI-shaped session recording from the 2000s, opening with a
/// <c>[Params]</c> section whose <c>Date</c> and <c>StartTime</c> keys give the session start.
/// </summary>
public sealed class PolarProTrainerHrmClassifier : IFileClassifier
{
    private const string Marker = "[Params]";

    public DataSource Source => DataSource.PolarProTrainerHrm;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.Text is not { Length: > 0 } text)
            return ClassifierVerdict.Reject("Couldn't find any text.");

        if (!text.StartsWith(Marker, StringComparison.Ordinal))
            return ClassifierVerdict.Reject("Couldn't find params section.");

        // StartsWith rather than the prototype's Substring comparisons, which threw IndexOutOfRange
        // on any line shorter than the key — turning a truncated header into an unexpected error
        // in the log rather than a plain "not mine".
        var date = ValueOf(probe.Lines, "Date=");
        var start = ValueOf(probe.Lines, "StartTime=");

        if (date is null || start is null)
            return ClassifierVerdict.Reject("Couldn't find Date and StartTime.");

        return TryReadStart(date, start, out var timestamp)
            ? ClassifierVerdict.Match(DataSpan.Session, timestamp)
            : ClassifierVerdict.Reject("Couldn't read Date and StartTime.");
    }

    private static string? ValueOf(IReadOnlyList<string>? lines, string key) =>
        lines
            ?.FirstOrDefault(line => line.StartsWith(key, StringComparison.Ordinal))
            ?[key.Length..].Trim();

    /// <summary><c>Date=20141027</c> and <c>StartTime=15:30:00.0</c>, as the format writes them.</summary>
    private static bool TryReadStart(string date, string start, out DateTime timestamp)
    {
        timestamp = default;

        if (
            !DateTime.TryParseExact(
                date,
                "yyyyMMdd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var day
            )
        )
            return false;

        // The fractional part is dropped: a session's start second is as fine as classification
        // needs, and the prototype dropped it too.
        var clock = start.Split('.')[0];

        if (
            !TimeSpan.TryParseExact(
                clock,
                @"hh\:mm\:ss",
                CultureInfo.InvariantCulture,
                out var time
            )
        )
            return false;

        timestamp = day + time;
        return true;
    }
}

/// <summary>
/// Polar ProTrainer's PDD day file. The date sits in the first cell of the third line, which is
/// the format's only identifying feature beyond the opening section marker.
/// </summary>
public sealed class PolarProTrainerPddClassifier : IFileClassifier
{
    private const string Marker = "[DayInfo]";

    public DataSource Source => DataSource.PolarProTrainerPdd;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.Text is not { Length: > 0 } text)
            return ClassifierVerdict.Reject("Couldn't find any text.");

        if (!text.StartsWith(Marker, StringComparison.Ordinal))
            return ClassifierVerdict.Reject("Couldn't find day info section.");

        var lines = probe.TakeLines(3);

        if (lines is null)
            return ClassifierVerdict.Reject("Couldn't get three lines.");

        var day = lines[2].Split('\t')[0];

        return DateTime.TryParseExact(
            day,
            "yyyyMMdd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var timestamp
        )
            ? ClassifierVerdict.Match(DataSpan.Day, timestamp)
            : ClassifierVerdict.Reject("Couldn't read the day.");
    }
}
