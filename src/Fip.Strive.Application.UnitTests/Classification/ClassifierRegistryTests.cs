using AwesomeAssertions;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.UnitTests.Classification;

public class ClassifierRegistryTests
{
    [Fact]
    public void Resolves_a_classifiers_identity_by_its_id()
    {
        var registry = new ClassifierRegistry([new Stub("a", DataSource.GoogleFitbitSteps, 3)]);

        registry.Find("a")!.Version.Should().Be(3);
        registry.Find("b").Should().BeNull();
    }

    [Fact]
    public void Two_classifiers_sharing_an_id_fail_at_construction()
    {
        // The id is the provenance of every result the classifier produces. Two of them means a
        // stored result cannot be attributed, and finding that out at startup beats finding it out
        // from a sweep that invalidated the wrong entries.
        var act = () =>
            new ClassifierRegistry([
                new Stub("a", DataSource.GoogleFitbitSteps, 1),
                new Stub("a", DataSource.GoogleFitbitFloors, 1),
            ]);

        act.Should().Throw<InvalidOperationException>().WithMessage("*'a'*");
    }

    [Fact]
    public void The_fingerprint_changes_when_a_version_changes()
    {
        var before = new ClassifierRegistry([new Stub("a", DataSource.GoogleFitbitSteps, 1)]);
        var after = new ClassifierRegistry([new Stub("a", DataSource.GoogleFitbitSteps, 2)]);

        after.Fingerprint.Should().NotBe(before.Fingerprint);
    }

    [Fact]
    public void The_fingerprint_changes_when_a_classifier_is_added()
    {
        // Which is what reaches the unknown queue: a file nothing recognised was decided by a set
        // that no longer exists, so it goes round again.
        var before = new ClassifierRegistry([new Stub("a", DataSource.GoogleFitbitSteps, 1)]);

        var after = new ClassifierRegistry([
            new Stub("a", DataSource.GoogleFitbitSteps, 1),
            new Stub("b", DataSource.Gpx, 1),
        ]);

        after.Fingerprint.Should().NotBe(before.Fingerprint);
    }

    [Fact]
    public void The_fingerprint_does_not_depend_on_registration_order()
    {
        var one = new ClassifierRegistry([
            new Stub("a", DataSource.GoogleFitbitSteps, 1),
            new Stub("b", DataSource.Gpx, 1),
        ]);

        var other = new ClassifierRegistry([
            new Stub("b", DataSource.Gpx, 1),
            new Stub("a", DataSource.GoogleFitbitSteps, 1),
        ]);

        other.Fingerprint.Should().Be(one.Fingerprint);
    }

    [Fact]
    public void Lists_the_sources_no_classifier_handles()
    {
        var registry = new ClassifierRegistry([new Stub("a", DataSource.GoogleFitbitSteps, 1)]);

        registry.UnhandledSources.Should().Contain(DataSource.Gpx);
        registry.UnhandledSources.Should().NotContain(DataSource.GoogleFitbitSteps);
        registry.UnhandledSources.Should().NotContain(DataSource.None);
    }

    /// <summary>
    /// The set as shipped recognises every source the enum names. The coverage matrix is built to
    /// show gaps anyway, because the next deferred format — Withings' EKG waveform, Garmin FIT —
    /// adds a source before it adds a classifier.
    /// </summary>
    [Fact]
    public void The_shipped_set_leaves_no_source_unhandled()
    {
        new ClassifierRegistry(ClassifierCatalog.Create()).UnhandledSources.Should().BeEmpty();
    }

    [Fact]
    public void A_classifiers_id_defaults_to_its_type_name()
    {
        var registry = new ClassifierRegistry(ClassifierCatalog.Create());

        registry
            .Find(nameof(Features.Classification.Classifiers.Google.GoogleFitbitStepsClassifier))
            .Should()
            .NotBeNull();
    }

    private sealed class Stub(string id, DataSource source, int version) : IFileClassifier
    {
        public string ClassifierId => id;

        public DataSource Source => source;

        public int Version => version;

        public ClassifierVerdict Classify(FileProbe probe) => ClassifierVerdict.Reject("stub");
    }
}
