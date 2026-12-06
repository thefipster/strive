using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Classifiers.Base;

/// <summary>
/// Recognises a delimited text export by its header line, and optionally reads the row date out of
/// the first data row. Most of the set is one of these with a header string.
/// </summary>
/// <remarks>
/// Requires a data row as well as a header, as the prototype did: a header-only file is a vendor's
/// empty export, and claiming it would send step 4 off to parse nothing. Where
/// <paramref name="dateColumn"/> is given the cell must parse even when the span is
/// <see cref="DataSpan.Multi"/> and the value is then discarded — that parse is load-bearing as a
/// check on the row's shape, which is how a Withings export is told from a file that merely starts
/// with the same three words.
/// </remarks>
public abstract class CsvClassifier(
    DataSource source,
    DataSpan span,
    string header,
    string delimiter = ",",
    int? dateColumn = null,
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

        // A byte-order mark is invisible in the file and fatal to an exact comparison. Trimmed
        // rather than compared against, which cannot change the answer for any file that matched
        // before: one that did had no mark to trim.
        if (header != lines[0].TrimStart('﻿'))
            return ClassifierVerdict.Reject("Couldn't match header.");

        if (dateColumn is not { } column)
            return ClassifierVerdict.Match(span);

        if (!ProbeDates.TryFromCsvCell(lines[1], delimiter, column, out var timestamp))
            return ClassifierVerdict.Reject($"Couldn't read a date from column {column}.");

        // Discarded for a multi-day file, which has no single moment to report, but only after it
        // has been required to parse.
        return ClassifierVerdict.Match(span, span == DataSpan.Multi ? null : timestamp);
    }
}
