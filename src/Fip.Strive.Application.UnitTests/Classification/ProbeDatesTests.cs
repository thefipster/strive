using System.Globalization;
using AwesomeAssertions;
using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.UnitTests.Classification;

public class ProbeDatesTests
{
    [Fact]
    public void Reads_a_plain_date()
    {
        ProbeDates.TryParse("2014-10-27", out var result).Should().BeTrue();

        result.Should().Be(new DateTime(2014, 10, 27));
        result.Kind.Should().Be(DateTimeKind.Unspecified);
    }

    /// <summary>
    /// The correction this type exists for. The prototype called <c>DateTime.Parse</c>, which
    /// converts an offset-bearing string to the machine's local time — so the same export
    /// classified to a different timestamp depending on where it ran, and CI disagreed with a
    /// developer's laptop for reasons neither could see.
    /// </summary>
    [Theory]
    [InlineData("2014-10-27T15:30:00.000+01:00")]
    [InlineData("2014-10-27T15:30:00.000-07:00")]
    [InlineData("2014-10-27T15:30:00.000Z")]
    public void Reads_an_offset_bearing_timestamp_as_the_clock_it_states(string written)
    {
        ProbeDates.TryParse(written, out var result).Should().BeTrue();

        result.Should().Be(new DateTime(2014, 10, 27, 15, 30, 0));
        result.Kind.Should().Be(DateTimeKind.Unspecified);
    }

    [Fact]
    public void Strips_the_quotes_a_csv_cell_arrives_with()
    {
        ProbeDates.TryParse("\"2014-10-27\"", out var result).Should().BeTrue();
        result.Should().Be(new DateTime(2014, 10, 27));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a date")]
    public void Refuses_what_it_cannot_read(string? written)
    {
        ProbeDates.TryParse(written, out _).Should().BeFalse();
    }

    [Fact]
    public void Reads_epoch_seconds_as_their_utc_clock()
    {
        ProbeDates.TryFromEpochSeconds("1414368000", out var result).Should().BeTrue();

        result.Should().Be(new DateTime(2014, 10, 27));
        result.Kind.Should().Be(DateTimeKind.Unspecified);
    }

    [Fact]
    public void Refuses_epoch_seconds_that_are_not_a_number()
    {
        ProbeDates.TryFromEpochSeconds("", out _).Should().BeFalse();
        ProbeDates.TryFromEpochSeconds("later", out _).Should().BeFalse();
    }

    [Fact]
    public void Reads_a_named_csv_column()
    {
        ProbeDates
            .TryFromCsvCell("weight,2014-10-27 07:00:00,80.5", ",", 1, out var result)
            .Should()
            .BeTrue();

        result.Should().Be(new DateTime(2014, 10, 27, 7, 0, 0));
    }

    [Fact]
    public void Refuses_a_csv_column_the_row_does_not_have()
    {
        ProbeDates.TryFromCsvCell("a,b", ",", 7, out _).Should().BeFalse();
    }

    [Fact]
    public void Reads_the_date_a_collection_directory_encodes()
    {
        ProbeDates
            .TryFromCollectionPath(
                "collection/2014.10.27 - 1530 - Autumn hike/track.gpx",
                out var result
            )
            .Should()
            .BeTrue();

        result.Should().Be(new DateTime(2014, 10, 27, 15, 30, 0));
    }

    [Theory]
    // No directory at all.
    [InlineData("track.gpx")]
    // A directory that does not follow the convention.
    [InlineData("downloads/track.gpx")]
    // The convention's separator, but no time part.
    [InlineData("collection/2014.10.27/track.gpx")]
    // A time too short to split.
    [InlineData("collection/2014.10.27 - 15 - Hike/track.gpx")]
    public void Refuses_a_path_that_encodes_no_date(string path)
    {
        ProbeDates.TryFromCollectionPath(path, out _).Should().BeFalse();
    }

    /// <summary>
    /// Invariant first, so the answer does not depend on the machine's culture. The ambient
    /// fallback is kept so a format the prototype accepted on a German developer's machine still
    /// classifies, which is the only reason it is there.
    /// </summary>
    [Fact]
    public void Reads_an_iso_date_whatever_the_ambient_culture_is()
    {
        var original = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            ProbeDates.TryParse("2014-10-27", out var result).Should().BeTrue();
            result.Should().Be(new DateTime(2014, 10, 27));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
