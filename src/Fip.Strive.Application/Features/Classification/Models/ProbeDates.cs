using System.Globalization;

namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>
/// The date readings classifiers take off a probe. Ported from the prototype's <c>DateHelper</c>,
/// with two deliberate corrections.
/// </summary>
/// <remarks>
/// <para>
/// First, everything returns a wall-clock <see cref="DateTime"/> with
/// <see cref="DateTimeKind.Unspecified"/>: the value the vendor wrote, unshifted. The prototype
/// called <c>DateTime.Parse</c>, which converts an offset-bearing string such as
/// <c>2014-10-27T12:00:00+01:00</c> into the <em>machine's</em> local time — so the same export
/// classified to a different timestamp depending on where it ran. The timestamp here is a coarse
/// "which day or session is this about" hint for step 4's bucketing, and the honest form of that is
/// the clock reading as written. Step 4 resolves zones properly, with a subject's timezone to hand.
/// </para>
/// <para>
/// Second, parsing is tried under the invariant culture before the ambient one. The prototype used
/// the ambient culture alone, which made a German developer's machine accept formats CI would
/// reject. The fallback is kept so nothing that classified before stops classifying.
/// </para>
/// </remarks>
public static class ProbeDates
{
    /// <summary>
    /// Parses a vendor-written date or timestamp into its wall-clock reading. Returns false for
    /// null, blank and unparseable values — a classifier that needs a date treats that as a
    /// rejection rather than substituting a default.
    /// </summary>
    public static bool TryParse(string? value, out DateTime result)
    {
        result = default;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        var text = value.Trim().Trim('"');

        // DateTimeOffset rather than DateTime: for an offset-bearing string its DateTime property
        // is the clock reading as written, where DateTime.Parse would shift it to local time.
        if (
            DateTimeOffset.TryParse(
                text,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var invariant
            )
        )
        {
            result = invariant.DateTime;
            return true;
        }

        if (
            DateTimeOffset.TryParse(
                text,
                CultureInfo.CurrentCulture,
                DateTimeStyles.None,
                out var ambient
            )
        )
        {
            result = ambient.DateTime;
            return true;
        }

        return false;
    }

    /// <summary>Unix epoch seconds, as Polar's generic period blobs carry them, read as UTC.</summary>
    public static bool TryFromEpochSeconds(string? value, out DateTime result)
    {
        result = default;

        if (
            !long.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var seconds
            )
        )
            return false;

        // Seconds past the epoch are unambiguously UTC; the kind is dropped so the stored value is
        // a wall clock like every other timestamp here, and that wall clock is the UTC one.
        result = DateTime.SpecifyKind(
            DateTime.UnixEpoch.AddSeconds(seconds),
            DateTimeKind.Unspecified
        );

        return true;
    }

    /// <summary>
    /// The one cell of a CSV data row that holds the row's date.
    /// </summary>
    /// <remarks>
    /// Splits on the delimiter without honouring quoting, exactly as the prototype did. That is
    /// wrong in general and right here: every header this is used with puts the date in a leading
    /// column, ahead of any quoted field, so a naive split reaches it and a real CSV reader would
    /// only add a dependency and a way to differ from the prototype.
    /// </remarks>
    public static bool TryFromCsvCell(string line, string delimiter, int index, out DateTime result)
    {
        result = default;
        var cells = line.Split(delimiter);

        return index < cells.Length && TryParse(cells[index], out result);
    }

    /// <summary>
    /// The date encoded in the directory a hand-curated collection file sat in — the
    /// <c>2014.10.27 - 1530 - Some Hike</c> convention behind the GPX, KML and GPSies exports,
    /// which carry no timestamp of their own.
    /// </summary>
    /// <remarks>
    /// Reads the path string rather than the filesystem. The prototype took a
    /// <see cref="DirectoryInfo"/> and demanded it exist, which cannot work against L0: the bytes
    /// live under their hash and the directory they arrived in exists only inside an archive
    /// manifest.
    /// </remarks>
    public static bool TryFromCollectionPath(string pathInArchive, out DateTime result)
    {
        result = default;

        var directory = DirectoryNameOf(pathInArchive);

        if (directory is null)
            return false;

        var parts = directory.Split(" - ");

        if (parts.Length < 2)
            return false;

        var date = parts[0].Replace('.', '-');
        var time = parts[1];

        if (time.Length < 4)
            return false;

        return TryParse($"{date} {time[..2]}:{time[2..4]}", out result);
    }

    /// <summary>Last directory segment of an archive-relative path, or null when it has none.</summary>
    private static string? DirectoryNameOf(string pathInArchive)
    {
        var segments = pathInArchive.Split('/', StringSplitOptions.RemoveEmptyEntries);

        return segments.Length < 2 ? null : segments[^2];
    }
}
