using AwesomeAssertions;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Fip.Strive.Application.UnitTests.Classification;

/// <summary>
/// The round-trip suite, ported from the prototype and widened to the whole set. Runs the real
/// engine — every registered classifier, discovered the way the application discovers them — over
/// one minimal sample per source.
/// </summary>
public class ClassifierCorpusTests
{
    private static readonly ClassifierRegistry Registry = new(ClassifierCatalog.Create());

    private static readonly ClassificationEngine Engine = new(
        ClassifierCatalog.Create(),
        Registry,
        NullLogger<ClassificationEngine>.Instance
    );

    public static TheoryData<CorpusCase> Corpus => new(ClassifierCorpusData.All);

    /// <summary>
    /// The guard that keeps the rest of this file honest: a classifier added without a sample
    /// fails here rather than going untested and unnoticed.
    /// </summary>
    [Fact]
    public void Every_registered_source_has_a_sample()
    {
        var covered = ClassifierCorpusData.All.Select(sample => sample.Source).ToHashSet();
        var registered = Registry.All.Select(descriptor => descriptor.Source).ToHashSet();

        registered.Except(covered).Should().BeEmpty();
    }

    [Fact]
    public void Every_sample_names_a_source_something_recognises()
    {
        var registered = Registry.All.Select(descriptor => descriptor.Source).ToHashSet();

        ClassifierCorpusData
            .All.Select(sample => sample.Source)
            .Where(source => !registered.Contains(source))
            .Should()
            .BeEmpty();
    }

    [Fact]
    public void The_whole_prototype_set_is_registered()
    {
        // Sixty-one, as the roadmap's step 3 says. A number in a test is usually a smell; here it
        // is the one assertion that notices a classifier quietly disappearing in a refactor.
        Registry.All.Should().HaveCount(61);
    }

    /// <summary>
    /// The assertion the whole file exists for. A sample reaching two classifiers is a collision
    /// — two formats that cannot be told apart — and the prototype's own suite checked exactly
    /// this, one vendor at a time.
    /// </summary>
    [Theory]
    [MemberData(nameof(Corpus))]
    public void Each_sample_is_claimed_by_exactly_one_classifier(CorpusCase sample)
    {
        var report = Engine.Classify(sample.Probe());

        report
            .Matches.Select(match => match.Classifier.Source)
            .Should()
            .BeEquivalentTo([sample.Source]);

        report.Confidence.Should().Be(ClassificationConfidence.Confident);
    }

    [Theory]
    [MemberData(nameof(Corpus))]
    public void Each_sample_classifies_to_its_expected_span_and_timestamp(CorpusCase sample)
    {
        var report = Engine.Classify(sample.Probe());

        var winner = report.Winner;

        winner.Should().NotBeNull();
        winner!.Verdict.Span.Should().Be(sample.Span);
        winner.Verdict.Timestamp.Should().Be(sample.Timestamp);
    }

    /// <summary>
    /// A stored timestamp with a kind would not go into a <c>timestamp</c> column, and a kind is
    /// also a claim about a zone that none of these files makes.
    /// </summary>
    [Theory]
    [MemberData(nameof(Corpus))]
    public void A_classified_timestamp_carries_no_timezone_kind(CorpusCase sample)
    {
        var timestamp = Engine.Classify(sample.Probe()).Winner?.Verdict.Timestamp;

        if (timestamp is { } value)
            value.Kind.Should().Be(DateTimeKind.Unspecified);
    }

    [Theory]
    [MemberData(nameof(Corpus))]
    public void Nothing_claims_a_sample_truncated_to_its_first_line(CorpusCase sample)
    {
        // Every classifier in the set needs a header and a record, or a JSON object with several
        // properties. A file that is only the first of those is a vendor's empty export, and
        // claiming it would send step 4 off to parse nothing.
        var header = sample.Content.Split('\n')[0];

        // Skipped for the formats whose whole content is one line — the XML tracks and the
        // single-line JSON samples, where "the first line" is the entire file.
        if (header.Length == sample.Content.TrimEnd('\n').Length)
            return;

        var probe = new CorpusCase(sample.Source, sample.Path, header, sample.Span).Probe();

        Engine.Classify(probe).Confidence.Should().Be(ClassificationConfidence.Unknown);
    }

    /// <summary>
    /// Fitbit exports the same <c>timestamp,beats per minute</c> shape per day and as a multi-day
    /// roll-up, and only the path says which — the one place a classifier in this set reads one.
    /// </summary>
    [Fact]
    public void The_fitbit_heart_rate_roll_up_is_told_from_a_single_day_by_its_path()
    {
        var sample = ClassifierCorpusData.All.Single(entry =>
            entry.Source == DataSource.GoogleFitbitHeartrate
        );

        var daily = Engine.Classify(sample.Probe("fitbit/daily_heart_rate.csv"));

        daily.Winner!.Verdict.Span.Should().Be(DataSpan.Multi);

        // Still timestamped, as the prototype had it: the first record's date is the start of the
        // range the roll-up covers, which is worth more than nothing even though the file spans
        // more than that day.
        daily.Winner.Verdict.Timestamp.Should().Be(new DateTime(2014, 10, 27, 15, 30, 0));
    }

    /// <summary>
    /// A track outside the collection layout is still a track. The prototype threw
    /// <c>DirectoryNotFoundException</c> here and swallowed it into a non-match, which pushed
    /// perfectly readable GPX into the unknown queue.
    /// </summary>
    [Fact]
    public void A_track_whose_folder_carries_no_date_is_still_claimed()
    {
        var sample = ClassifierCorpusData.All.Single(entry => entry.Source == DataSource.Gpx);

        var report = Engine.Classify(sample.Probe("downloads/some-track.gpx"));

        report.Confidence.Should().Be(ClassificationConfidence.Confident);
        report.Winner!.Verdict.Span.Should().Be(DataSpan.Session);
        report.Winner.Verdict.Timestamp.Should().BeNull();
    }
}
