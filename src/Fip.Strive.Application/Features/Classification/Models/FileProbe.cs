using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml;

namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>
/// The cheap signals every classifier reads: a bounded head of the file's bytes, decoded the few
/// ways a vendor export is ever shaped. Built once per catalog entry and handed to all of them, so
/// recognising a file costs one short read however many classifiers are registered.
/// </summary>
/// <remarks>
/// Ported from the prototype's <c>FileProbe</c>, with one change forced by L0: content is
/// addressed by hash, so there is no file on disk at a meaningful path and nothing here opens one.
/// The probe is constructed from bytes the caller already has, and the paths the blob was filed
/// under travel alongside them — see <see cref="Paths"/>.
/// </remarks>
public sealed class FileProbe
{
    /// <summary>
    /// How much of the file the probe sees. The prototype's figure, kept: every classifier in the
    /// set decides on a header, the first record, or a handful of JSON properties, and reading more
    /// would cost a second disk page per entry across the whole catalog for nothing.
    /// </summary>
    public const int HeadBytes = 4096;

    private static readonly UTF8Encoding Utf8NoBom = new(false);

    public FileProbe(
        string hash,
        ReadOnlyMemory<byte> head,
        IReadOnlyList<string> paths,
        Encoding? encoding = null
    )
    {
        Hash = hash;
        Bytes = head;

        // Sorted and defensively copied: a classifier that reads a path must get the same answer
        // on every run, and the occurrence order a query happens to return is not that.
        Paths = paths.Order(StringComparer.Ordinal).ToArray();

        IsText = LooksLikeText(head.Span);

        if (!IsText)
            return;

        Text = (encoding ?? Utf8NoBom).GetString(head.Span);
        Lines = ReadLines(Text).ToList();
        JsonValues = TryReadJsonValues(head);
        JsonTags = JsonValues?.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        XmlTags = ReadXmlTags(Text);
    }

    /// <summary>The catalog entry this probe is of — its content hash.</summary>
    public string Hash { get; }

    /// <summary>
    /// Every path this content was filed under, across all packages, ordered. A blob reached by
    /// several paths has several; a classifier that looks at a path should look at all of them
    /// (<see cref="HasPathSegment"/>) rather than pick one.
    /// </summary>
    public IReadOnlyList<string> Paths { get; }

    /// <summary>First path, for display and for the handful of classifiers that read a date out of
    /// the directory a file sat in. Empty when the entry somehow has no manifest row.</summary>
    public string Path => Paths.Count > 0 ? Paths[0] : string.Empty;

    public ReadOnlyMemory<byte> Bytes { get; }

    public bool IsText { get; }

    public string? Text { get; }

    public IReadOnlyList<string>? Lines { get; }

    /// <summary>Scalar JSON properties found in the head, by name. Objects and arrays are reported
    /// as present with a null value — which is why this and <see cref="JsonTags"/> differ in use:
    /// a classifier needing a value reads here, one needing only presence reads the tags.</summary>
    public IReadOnlyDictionary<string, string?>? JsonValues { get; }

    public IReadOnlySet<string>? JsonTags { get; }

    /// <summary>XML element and attribute local names found in the head, merged. The head is
    /// usually a truncated document, so this is what could be scanned before it ran out.</summary>
    public IReadOnlySet<string>? XmlTags { get; }

    /// <summary>Lowercase extension of the first path, including the dot, or empty.</summary>
    public string Extension => System.IO.Path.GetExtension(Path).ToLowerInvariant();

    /// <summary>
    /// Whether any path this content was filed under contains <paramref name="segment"/>. The
    /// prototype asked this of the single absolute path it had; with a blob reachable by several,
    /// any of them saying so is the honest reading.
    /// </summary>
    public bool HasPathSegment(string segment) =>
        Paths.Any(path => path.Contains(segment, StringComparison.OrdinalIgnoreCase));

    /// <summary>The first <paramref name="count"/> lines, or null when there are fewer.</summary>
    public string[]? TakeLines(int count)
    {
        if (Lines is null)
            return null;

        return Lines.Count < count ? null : Lines.Take(count).ToArray();
    }

    /// <summary>
    /// A null byte means binary; beyond that, the share of printable ASCII decides. Same rule and
    /// same threshold as the prototype, so a file it called text is still text here.
    /// </summary>
    private static bool LooksLikeText(ReadOnlySpan<byte> head)
    {
        if (head.Length == 0)
            return false;

        var printable = 0;

        foreach (var value in head)
        {
            if (value == 0)
                return false;

            if (value is >= 0x20 and <= 0x7E or 0x09 or 0x0A or 0x0D)
                printable++;
        }

        return (double)printable / head.Length > 0.9;
    }

    private static IEnumerable<string> ReadLines(string text)
    {
        using var reader = new StringReader(text);

        while (reader.ReadLine() is { } line)
            yield return line;
    }

    /// <summary>
    /// Reads the head as JSON with <c>isFinalBlock: false</c>, which is what lets a truncated
    /// document still yield its leading properties instead of failing outright.
    /// </summary>
    private static Dictionary<string, string?>? TryReadJsonValues(ReadOnlyMemory<byte> head)
    {
        try
        {
            return ReadJsonValues(head.Span);
        }
        catch (Exception)
        {
            // Not JSON, or not enough of it to tell, or a number no double can hold. Caught
            // broadly on purpose: the probe is built for every catalog entry before any classifier
            // runs, so anything that escapes here would take out the whole classification of that
            // entry over a JSON reading that is optional to begin with. A classifier reading
            // JsonValues gets null, as it does for a CSV.
            return null;
        }
    }

    private static Dictionary<string, string?> ReadJsonValues(ReadOnlySpan<byte> head)
    {
        var properties = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var reader = new Utf8JsonReader(head, isFinalBlock: false, state: default);
        string? name = null;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                name = reader.GetString();
                continue;
            }

            if (name is null)
                continue;

            // First value wins: a property repeated inside a long array is the same property, and
            // the leading occurrence is the one a classifier means.
            if (!properties.ContainsKey(name))
                properties[name] = ReadScalar(ref reader);

            name = null;
        }

        return properties;
    }

    /// <summary>
    /// Objects and arrays read as null — present, with no scalar to offer. Classifiers that need a
    /// value never ask for one of those; classifiers that need presence are satisfied by the key.
    /// </summary>
    private static string? ReadScalar(ref Utf8JsonReader reader) =>
        reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Number => reader.TryGetInt64(out var integer)
                ? integer.ToString(CultureInfo.InvariantCulture)
                : reader.GetDouble().ToString(CultureInfo.InvariantCulture),
            JsonTokenType.True => "true",
            JsonTokenType.False => "false",
            JsonTokenType.Null => "null",
            _ => null,
        };

    /// <summary>
    /// Scans as far into the head as the XML reader gets. A truncated document throws part-way
    /// through, and what was collected up to that point is the answer — a root element and its
    /// attributes are all any classifier here asks for.
    /// </summary>
    private static HashSet<string> ReadXmlTags(string text)
    {
        var tags = new HashSet<string>(StringComparer.Ordinal);

        // A byte-order mark is legal in the file and illegal mid-string to XmlReader, and the
        // prototype's retry-without-it is the whole reason KML exports classify at all.
        foreach (var candidate in Candidates(text))
        {
            try
            {
                Scan(tags, candidate);
                return tags;
            }
            catch (XmlException)
            {
                // Either the head stopped mid-document — in which case tags holds what was read
                // and the next candidate adds nothing — or this candidate is not well formed and
                // the next one may be.
            }
        }

        return tags;
    }

    private static IEnumerable<string> Candidates(string text)
    {
        var normalized = Consolidate(text);
        yield return normalized;

        var trimmed = normalized.TrimStart('﻿');

        if (!ReferenceEquals(trimmed, normalized) && trimmed.Length != normalized.Length)
            yield return trimmed;
    }

    /// <summary>CRLF to LF, then runs of blank lines collapsed — the prototype's normalisation,
    /// which some hand-edited exports need before the reader will accept them.</summary>
    private static string Consolidate(string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);

        while (text.Contains("\n\n", StringComparison.Ordinal))
            text = text.Replace("\n\n", "\n", StringComparison.Ordinal);

        return text;
    }

    private static void Scan(HashSet<string> tags, string text)
    {
        using var reader = XmlReader.Create(
            new StringReader(text),
            new XmlReaderSettings
            {
                IgnoreComments = true,
                IgnoreWhitespace = true,
                DtdProcessing = DtdProcessing.Ignore,
            }
        );

        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element)
                continue;

            tags.Add(reader.LocalName);

            if (!reader.HasAttributes)
                continue;

            while (reader.MoveToNextAttribute())
                tags.Add(reader.LocalName);

            reader.MoveToElement();
        }
    }
}
