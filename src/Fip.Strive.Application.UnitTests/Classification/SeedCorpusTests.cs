using AwesomeAssertions;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services;
using Fip.Strive.Application.UnitTests.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;

namespace Fip.Strive.Application.UnitTests.Classification;

/// <summary>
/// The same engine against the real exports in <c>testdata/</c> — files nobody wrote for a test,
/// which is what makes this different from the synthetic corpus next to it.
/// </summary>
/// <remarks>
/// The corpus is not committed and these tests skip where it is absent, so they are a local check
/// rather than a gate. <see cref="ClassifierCorpusTests"/> is the one that runs everywhere.
/// </remarks>
public class SeedCorpusTests
{
    private static readonly ClassificationEngine Engine = new(
        ClassifierCatalog.Create(),
        new ClassifierRegistry(ClassifierCatalog.Create()),
        NullLogger<ClassificationEngine>.Instance
    );

    public static TheoryData<string> PolarActivities =>
        new(RepositoryFiles.Under("polar/flow/activity"));

    public static TheoryData<string, DataSource> Others =>
        new()
        {
            { "thefipster/bodyweight/weights.json", DataSource.TheFipsterAppWeight },
            { "thefipster/bodyweight/weights_manual.json", DataSource.TheFipsterAppWeight },
            { "thefipster/plog/plog.csv", DataSource.TheFipsterAppPlog },
        };

    /// <summary>
    /// Thirteen real Polar Flow activity exports spanning 2014 to 2024, which between them cover
    /// both shapes the format has had — the point the prototype's own two-variant test was making.
    /// </summary>
    [CorpusTheory]
    [MemberData(nameof(PolarActivities))]
    public void Every_polar_flow_activity_export_classifies_to_its_own_day(string path)
    {
        var report = Engine.Classify(Probe(path));

        report.Confidence.Should().Be(ClassificationConfidence.Confident);
        report.Winner!.Classifier.Source.Should().Be(DataSource.PolarFlowActivity);
        report.Winner.Verdict.Span.Should().Be(DataSpan.Day);

        // The exports are named for the day they cover, so the file name is an independent check
        // on the date read out of the contents.
        var expected = DateTime.Parse(Path.GetFileName(path)[9..19]);

        report.Winner.Verdict.Timestamp.Should().Be(expected);
    }

    [CorpusTheory]
    [MemberData(nameof(Others))]
    public void Each_seed_export_classifies_to_its_source(string relativePath, DataSource expected)
    {
        var report = Engine.Classify(Probe(Path.Combine(RepositoryFiles.TestData, relativePath)));

        report.Confidence.Should().Be(ClassificationConfidence.Confident);
        report.Winner!.Classifier.Source.Should().Be(expected);
    }

    [CorpusFact]
    public void No_seed_export_is_claimed_by_more_than_one_classifier()
    {
        var files = Directory.EnumerateFiles(
            RepositoryFiles.TestData,
            "*",
            SearchOption.AllDirectories
        );

        foreach (var path in files)
        {
            var report = Engine.Classify(Probe(path));

            report
                .Matches.Should()
                .HaveCount(1, "{0} should be claimed by exactly one classifier", path);
        }
    }

    /// <summary>
    /// Reads the file the way <c>ProbeFactory</c> does — a bounded head, and the path as it would
    /// appear in an archive manifest rather than as an absolute path on this machine.
    /// </summary>
    private static FileProbe Probe(string path)
    {
        using var stream = File.OpenRead(path);

        var buffer = new byte[FileProbe.HeadBytes];
        var read = stream.ReadAtLeast(buffer, FileProbe.HeadBytes, throwOnEndOfStream: false);

        var relative = Path.GetRelativePath(RepositoryFiles.TestData, path)
            .Replace(Path.DirectorySeparatorChar, '/');

        return new FileProbe(path, buffer.AsMemory(0, read), [relative]);
    }
}
