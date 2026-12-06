using AwesomeAssertions;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Fip.Strive.Application.Features.Jobs.Models;
using Fip.Strive.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Fip.Strive.IntegrationTests;

/// <summary>
/// Classification end to end: a real archive through the real job engine against real Postgres,
/// with the real classifier set.
/// </summary>
[Collection(PostgresCollection.Name)]
public class ClassifyJobTests(PostgresFixture postgres)
{
    private const string PolarActivity =
        """{"exportVersion":"1.3","date":"2014-10-27","samples":[{"time":"00:00:00"}]}""";

    private const string FitbitSteps = "timestamp,steps\n2014-10-27,8123\n";

    [Fact]
    public async Task An_import_queues_its_new_entries_and_the_runner_classifies_them()
    {
        await using var harness = await PipelineHarness.CreateAsync(postgres);

        var archive = ZipBuilder.Create(
            harness.ArchiveDirectory,
            "export.zip",
            ("polar/activity-2014-10-27.json", PolarActivity),
            ("fitbit/steps.csv", FitbitSteps)
        );

        await harness.StageAndEnqueueAsync(archive);
        await harness.Jobs.RunUntilIdleAsync();

        await using var context = harness.Jobs.CreateContext();

        // One unpack unit plus one classification unit per catalog entry, all settled.
        var jobs = await context.Jobs.AsNoTracking().ToListAsync();

        jobs.Should().HaveCount(3);
        jobs.Should().OnlyContain(job => job.State == JobState.Succeeded);
        jobs.Count(job => job.Kind == ClassifyJobHandler.JobKind).Should().Be(2);

        var classifications = await context.CatalogClassifications.AsNoTracking().ToListAsync();

        classifications
            .Select(classification => classification.Source)
            .Should()
            .BeEquivalentTo([DataSource.PolarFlowActivity, DataSource.GoogleFitbitSteps]);

        classifications
            .Should()
            .OnlyContain(classification =>
                classification.Confidence == ClassificationConfidence.Confident
                && classification.MatchCount == 1
            );
    }

    [Fact]
    public async Task A_classification_records_the_classifier_and_version_that_produced_it()
    {
        await using var harness = await PipelineHarness.CreateAsync(postgres);

        var archive = ZipBuilder.Create(
            harness.ArchiveDirectory,
            "export.zip",
            ("polar/activity-2014-10-27.json", PolarActivity)
        );

        await harness.StageAndEnqueueAsync(archive);
        await harness.Jobs.RunUntilIdleAsync();

        await using var context = harness.Jobs.CreateContext();

        var match = await context.ClassificationMatches.AsNoTracking().SingleAsync();

        match.ClassifierId.Should().Be("PolarFlowActivityClassifier");
        match.ClassifierVersion.Should().Be(1);
        match.Source.Should().Be(DataSource.PolarFlowActivity);
        match.Span.Should().Be(DataSpan.Day);
        match.Timestamp.Should().Be(new DateTime(2014, 10, 27));

        var classification = await context.CatalogClassifications.AsNoTracking().SingleAsync();

        classification.SetFingerprint.Should().Be(harness.Classifiers.Fingerprint);
        classification.Timestamp.Should().Be(new DateTime(2014, 10, 27));
    }

    [Fact]
    public async Task A_file_nothing_recognises_is_recorded_as_unknown_rather_than_left_out()
    {
        // The whole point of the unknown queue: a deferred format has to be visible, and an entry
        // with no row at all is indistinguishable from one nothing has looked at.
        await using var harness = await PipelineHarness.CreateAsync(postgres);

        var archive = ZipBuilder.Create(
            harness.ArchiveDirectory,
            "export.zip",
            ("notes/readme.txt", "nothing in the set recognises this\n")
        );

        await harness.StageAndEnqueueAsync(archive);
        await harness.Jobs.RunUntilIdleAsync();

        await using var context = harness.Jobs.CreateContext();

        var classification = await context.CatalogClassifications.AsNoTracking().SingleAsync();

        classification.Confidence.Should().Be(ClassificationConfidence.Unknown);
        classification.MatchCount.Should().Be(0);
        classification.Source.Should().BeNull();

        (await context.ClassificationMatches.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Classifying_twice_replaces_the_result_rather_than_adding_to_it()
    {
        // Which is what makes the unit safe for startup recovery to re-run.
        await using var harness = await PipelineHarness.CreateAsync(postgres);

        var archive = ZipBuilder.Create(
            harness.ArchiveDirectory,
            "export.zip",
            ("polar/activity-2014-10-27.json", PolarActivity)
        );

        await harness.StageAndEnqueueAsync(archive);
        await harness.Jobs.RunUntilIdleAsync();

        var entryHash = await EntryHashAsync(harness);

        await harness.Jobs.EnqueueAsync(ClassifyJobHandler.JobKind, entryHash);
        await harness.Jobs.RunUntilIdleAsync();

        await using var context = harness.Jobs.CreateContext();

        (await context.CatalogClassifications.CountAsync()).Should().Be(1);
        (await context.ClassificationMatches.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task A_catalogued_entry_whose_blob_is_gone_fails_the_unit_rather_than_filing_it_as_unknown()
    {
        await using var harness = await PipelineHarness.CreateAsync(postgres);

        var archive = ZipBuilder.Create(
            harness.ArchiveDirectory,
            "export.zip",
            ("fitbit/steps.csv", FitbitSteps)
        );

        await harness.StageAndEnqueueAsync(archive);
        await harness.Jobs.RunUntilIdleAsync();

        var entryHash = await EntryHashAsync(harness);

        // A storage fault, not an unclassifiable file. Filing it as unknown would bury it in a
        // queue nobody rereads; failing the unit puts it on the jobs page with a reason.
        File.Delete(BlobPathOf(harness, entryHash));

        await using (var reset = harness.Jobs.CreateContext())
        {
            await reset
                .CatalogClassifications.Where(classification => classification.Hash == entryHash)
                .ExecuteDeleteAsync();
        }

        await harness.Jobs.EnqueueAsync(ClassifyJobHandler.JobKind, entryHash);
        await harness.Jobs.RunUntilIdleAsync();

        await using var context = harness.Jobs.CreateContext();

        var job = await context
            .Jobs.AsNoTracking()
            .SingleAsync(candidate =>
                candidate.Kind == ClassifyJobHandler.JobKind && candidate.TargetKey == entryHash
            );

        job.State.Should().Be(JobState.Failed);
        job.Error.Should().Contain("no blob");
    }

    [Fact]
    public async Task The_diagnoser_reports_every_classifiers_verdict_for_one_entry()
    {
        await using var harness = await PipelineHarness.CreateAsync(postgres);

        var archive = ZipBuilder.Create(
            harness.ArchiveDirectory,
            "export.zip",
            ("notes/readme.txt", "nothing in the set recognises this\n")
        );

        await harness.StageAndEnqueueAsync(archive);
        await harness.Jobs.RunUntilIdleAsync();

        var entryHash = await EntryHashAsync(harness);

        var diagnosis = await harness.WithScopeAsync<IEntryDiagnoser, EntryDiagnosis?>(diagnoser =>
            diagnoser.DiagnoseAsync(entryHash)
        );

        diagnosis.Should().NotBeNull();
        diagnosis!.Rows.Should().HaveCount(harness.Classifiers.All.Count);
        diagnosis.Rows.Should().OnlyContain(row => !row.IsMatch);
        diagnosis.Rows.Should().OnlyContain(row => row.Rejection != null);
        diagnosis.Paths.Should().BeEquivalentTo(["notes/readme.txt"]);
        diagnosis.IsText.Should().BeTrue();
    }

    private static async Task<string> EntryHashAsync(PipelineHarness harness)
    {
        await using var context = harness.Jobs.CreateContext();

        return await context
            .CatalogEntries.AsNoTracking()
            .Select(entry => entry.Hash)
            .SingleAsync();
    }

    private static string BlobPathOf(PipelineHarness harness, string hash) =>
        Path.Combine(harness.Paths.Blobs, hash[..2], hash[2..4], hash);
}
