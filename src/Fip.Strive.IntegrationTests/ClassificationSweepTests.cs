using AwesomeAssertions;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Fip.Strive.Application.Features.Jobs.Models;
using Fip.Strive.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Fip.Strive.IntegrationTests;

/// <summary>
/// The staleness mechanic step 2 deferred, which is step 3's to prove: a classifier version bump
/// re-queues that classifier's work and leaves everything else alone.
/// </summary>
[Collection(PostgresCollection.Name)]
public class ClassificationSweepTests(PostgresFixture postgres)
{
    private const string PolarActivity =
        """{"exportVersion":"1.3","date":"2014-10-27","samples":[{"time":"00:00:00"}]}""";

    private const string FitbitSteps = "timestamp,steps\n2014-10-27,8123\n";

    private const string Unrecognised = "nothing in the set recognises this\n";

    [Fact]
    public async Task A_version_bump_marks_only_that_classifiers_entries_stale()
    {
        await using var harness = await ClassifiedCatalog();

        var polar = await HashOfAsync(harness, DataSource.PolarFlowActivity);
        var fitbit = await HashOfAsync(harness, DataSource.GoogleFitbitSteps);

        await BumpAsync(harness, "PolarFlowActivityClassifier");

        var stale = await SweepAsync(harness);

        // Two of the three: the Polar entry, whose classifier moved, and the unrecognised one,
        // which every change to the set re-queues. The Fitbit entry is confidently claimed by a
        // classifier that did not move, and is left exactly where it is — which is the whole point
        // of storing a version per match rather than one per entry.
        stale.Should().Be(2);

        (await StateOfAsync(harness, polar)).Should().Be(JobState.Stale);
        (await StateOfAsync(harness, fitbit)).Should().Be(JobState.Succeeded);
    }

    [Fact]
    public async Task A_stale_unit_is_picked_up_without_a_restart()
    {
        // Step 2 recovered Stale only at startup, which was enough while nothing produced it. A
        // reclassification that took effect at the next restart would be a surprising thing to
        // call self-healing, so the claim takes Stale alongside Pending.
        await using var harness = await ClassifiedCatalog();

        var polar = await HashOfAsync(harness, DataSource.PolarFlowActivity);

        await BumpAsync(harness, "PolarFlowActivityClassifier");
        await SweepAsync(harness);

        await harness.Jobs.RunUntilIdleAsync();

        (await StateOfAsync(harness, polar)).Should().Be(JobState.Succeeded);
    }

    [Fact]
    public async Task An_unrecognised_entry_is_swept_whenever_the_set_changes()
    {
        // How a newly written classifier reaches the files that were waiting for it: an unknown
        // entry carries no match row, so nothing else would ever re-queue it.
        await using var harness = await ClassifiedCatalog();

        var unknown = await UnknownHashAsync(harness);

        await BumpAsync(harness, "PolarFlowActivityClassifier");
        await SweepAsync(harness);

        (await StateOfAsync(harness, unknown)).Should().Be(JobState.Stale);
    }

    [Fact]
    public async Task An_unchanged_set_sweeps_nothing()
    {
        await using var harness = await ClassifiedCatalog();

        (await SweepAsync(harness)).Should().Be(0);

        await using var context = harness.Jobs.CreateContext();

        (await context.Jobs.CountAsync(job => job.State == JobState.Stale)).Should().Be(0);
    }

    [Fact]
    public async Task A_running_unit_is_never_marked_stale_from_outside_the_runner()
    {
        // A claimed row belongs to the worker holding it. Marking it stale would let the pump hand
        // the same unit to a second worker while the first is still inside its handler.
        await using var harness = await ClassifiedCatalog();

        var polar = await HashOfAsync(harness, DataSource.PolarFlowActivity);

        await using (var context = harness.Jobs.CreateContext())
        {
            await context
                .Jobs.Where(job => job.TargetKey == polar)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(job => job.State, JobState.Running)
                );
        }

        await BumpAsync(harness, "PolarFlowActivityClassifier");
        await SweepAsync(harness);

        (await StateOfAsync(harness, polar)).Should().Be(JobState.Running);
    }

    [Fact]
    public async Task Queueing_the_unclassified_leaves_what_is_already_classified_alone()
    {
        await using var harness = await ClassifiedCatalog();

        var queued = await harness.WithScopeAsync<IClassificationScheduler, int>(scheduler =>
            scheduler.QueueUnclassifiedAsync()
        );

        queued.Should().Be(0);
    }

    [Fact]
    public async Task Queueing_everything_re_queues_every_entry()
    {
        await using var harness = await ClassifiedCatalog();

        var queued = await harness.WithScopeAsync<IClassificationScheduler, int>(scheduler =>
            scheduler.QueueAllAsync()
        );

        await using var context = harness.Jobs.CreateContext();
        var entries = await context.CatalogEntries.CountAsync();

        queued.Should().Be(entries);

        (
            await context.Jobs.CountAsync(job =>
                job.Kind == ClassifyJobHandler.JobKind && job.State == JobState.Pending
            )
        )
            .Should()
            .Be(entries);
    }

    /// <summary>
    /// An archive holding one file per outcome — a Polar activity, a Fitbit CSV, and something
    /// nothing recognises — imported and classified.
    /// </summary>
    private async Task<PipelineHarness> ClassifiedCatalog()
    {
        var harness = await PipelineHarness.CreateAsync(postgres);

        var archive = ZipBuilder.Create(
            harness.ArchiveDirectory,
            "export.zip",
            ("polar/activity-2014-10-27.json", PolarActivity),
            ("fitbit/steps.csv", FitbitSteps),
            ("notes/readme.txt", Unrecognised)
        );

        await harness.StageAndEnqueueAsync(archive);
        await harness.Jobs.RunUntilIdleAsync();

        return harness;
    }

    /// <summary>
    /// Ages a stored result rather than editing a classifier's source, which is the same thing
    /// from the sweep's point of view — a stored version that disagrees with the registry — and is
    /// the only way to express it without a fake classifier set that would not be the real one.
    /// </summary>
    private static async Task BumpAsync(PipelineHarness harness, string classifierId)
    {
        await using var context = harness.Jobs.CreateContext();

        var affected = await context
            .ClassificationMatches.Where(match => match.ClassifierId == classifierId)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(match => match.ClassifierVersion, 0)
            );

        affected.Should().BeGreaterThan(0, "the fixture must hold a match for {0}", classifierId);

        // The fingerprint moves with any version change, and the sweep's unrecognised-entry pass
        // keys on it. Ageing it is what a redeployed set looks like to a stored row.
        await context.CatalogClassifications.ExecuteUpdateAsync(setters =>
            setters.SetProperty(classification => classification.SetFingerprint, "stale")
        );
    }

    private static Task<int> SweepAsync(PipelineHarness harness) =>
        harness.WithScopeAsync<IClassificationScheduler, int>(scheduler =>
            scheduler.SweepStaleAsync()
        );

    private static async Task<string> HashOfAsync(PipelineHarness harness, DataSource source)
    {
        await using var context = harness.Jobs.CreateContext();

        return await context
            .CatalogClassifications.AsNoTracking()
            .Where(classification => classification.Source == source)
            .Select(classification => classification.Hash)
            .SingleAsync();
    }

    private static async Task<string> UnknownHashAsync(PipelineHarness harness)
    {
        await using var context = harness.Jobs.CreateContext();

        return await context
            .CatalogClassifications.AsNoTracking()
            .Where(classification => classification.Confidence == ClassificationConfidence.Unknown)
            .Select(classification => classification.Hash)
            .SingleAsync();
    }

    private static async Task<JobState> StateOfAsync(PipelineHarness harness, string targetKey)
    {
        await using var context = harness.Jobs.CreateContext();

        return await context
            .Jobs.AsNoTracking()
            .Where(job => job.Kind == ClassifyJobHandler.JobKind && job.TargetKey == targetKey)
            .Select(job => job.State)
            .SingleAsync();
    }
}
