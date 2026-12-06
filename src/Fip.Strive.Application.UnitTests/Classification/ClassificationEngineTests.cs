using System.Text;
using AwesomeAssertions;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Microsoft.Extensions.Logging.Abstractions;

namespace Fip.Strive.Application.UnitTests.Classification;

public class ClassificationEngineTests
{
    [Fact]
    public void One_match_is_confident()
    {
        var report = Classify(Match(DataSource.Gpx), Reject("not mine"));

        report.Confidence.Should().Be(ClassificationConfidence.Confident);
        report.Winner!.Classifier.Source.Should().Be(DataSource.Gpx);
    }

    [Fact]
    public void No_match_is_unknown_rather_than_an_error()
    {
        var report = Classify(Reject("not mine"), Reject("nor mine"));

        report.Confidence.Should().Be(ClassificationConfidence.Unknown);
        report.Winner.Should().BeNull();
        report.Matches.Should().BeEmpty();
    }

    [Fact]
    public void Two_matches_are_ambiguous_with_no_winner()
    {
        // No tie-break. Two classifiers claiming one file is either a bug or two formats that
        // genuinely cannot be told apart, and picking one would hide whichever it is.
        var report = Classify(Match(DataSource.Gpx), Match(DataSource.Kml));

        report.Confidence.Should().Be(ClassificationConfidence.Ambiguous);
        report.Winner.Should().BeNull();
        report.Matches.Should().HaveCount(2);
    }

    [Fact]
    public void Every_classifier_is_asked_even_after_one_has_matched()
    {
        // The short-circuit would be free performance and would cost the ambiguous state, which is
        // the only thing that surfaces a collision.
        var second = new Counting(Match(DataSource.Kml));

        Classify(Match(DataSource.Gpx), second);

        second.Calls.Should().Be(1);
    }

    [Fact]
    public void Every_verdict_is_reported_including_the_rejections()
    {
        // What the diagnostic view shows: storing a row per rejection would be tens of millions of
        // rows saying no, so the engine reproduces them on demand instead.
        var report = Classify(Match(DataSource.Gpx), Reject("Couldn't match header."));

        report.Outcomes.Should().HaveCount(2);
        report
            .Outcomes.Should()
            .ContainSingle(outcome => outcome.Verdict.Rejection == "Couldn't match header.");
    }

    [Fact]
    public void A_classifier_that_throws_is_contained_as_a_rejection()
    {
        // One broken classifier must not stop the other sixty from deciding — and the message
        // belongs in front of whoever opens the entry, not only in the log.
        var report = Classify(new Throwing(), Match(DataSource.Gpx));

        report.Confidence.Should().Be(ClassificationConfidence.Confident);
        report
            .Outcomes.Select(outcome => outcome.Verdict.Rejection)
            .Should()
            .ContainSingle(rejection => rejection != null && rejection.Contains("deliberate"));
    }

    [Fact]
    public void The_report_carries_the_set_that_produced_it()
    {
        var classifiers = new IFileClassifier[] { Match(DataSource.Gpx) };
        var registry = new ClassifierRegistry(classifiers);

        var report = new ClassificationEngine(
            classifiers,
            registry,
            NullLogger<ClassificationEngine>.Instance
        ).Classify(Probe());

        report.SetFingerprint.Should().Be(registry.Fingerprint);
    }

    private static ClassificationReport Classify(params IFileClassifier[] classifiers) =>
        new ClassificationEngine(
            classifiers,
            new ClassifierRegistry(classifiers),
            NullLogger<ClassificationEngine>.Instance
        ).Classify(Probe());

    private static FileProbe Probe() =>
        new("hash", new UTF8Encoding(false).GetBytes("anything"), ["sample.txt"]);

    private static Stub Match(DataSource source) =>
        new(
            $"{source}-match",
            source,
            ClassifierVerdict.Match(DataSpan.Session, new DateTime(2014, 10, 27))
        );

    private static Stub Reject(string reason) =>
        // The reason is part of the id so two rejecting stubs in one test do not collide on it,
        // which the registry refuses by design.
        new($"reject-{reason}", DataSource.WithingsOther, ClassifierVerdict.Reject(reason));

    private class Stub(string id, DataSource source, ClassifierVerdict verdict) : IFileClassifier
    {
        public string ClassifierId => id;

        public DataSource Source => source;

        public int Version => 1;

        public virtual ClassifierVerdict Classify(FileProbe probe) => verdict;
    }

    private sealed class Counting(Stub inner) : IFileClassifier
    {
        public int Calls { get; private set; }

        public string ClassifierId => "counting";

        public DataSource Source => inner.Source;

        public int Version => 1;

        public ClassifierVerdict Classify(FileProbe probe)
        {
            Calls++;
            return inner.Classify(probe);
        }
    }

    private sealed class Throwing : IFileClassifier
    {
        public string ClassifierId => "throwing";

        public DataSource Source => DataSource.StravaActivities;

        public int Version => 1;

        public ClassifierVerdict Classify(FileProbe probe) =>
            throw new InvalidOperationException("a deliberate failure");
    }
}
