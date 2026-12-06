using AwesomeAssertions;
using Fip.Strive.Application.Features.Catalog.Models;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Infrastructure;
using Fip.Strive.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Fip.Strive.IntegrationTests;

/// <summary>
/// What the classification tables guarantee on their own, without the engine: one verdict per
/// entry, one claim per classifier, no orphans, and enums and timestamps stored the way the rest
/// of this schema stores them.
/// </summary>
[Collection(PostgresCollection.Name)]
public class ClassificationSchemaTests(PostgresFixture postgres)
{
    private const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private const string OtherHash =
        "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210";

    /// <summary>
    /// A local reading with no zone to it, which is what a vendor export carries — see
    /// <see cref="ProbeDates"/> for why none is invented here.
    /// </summary>
    private static readonly DateTime Reading = new(2014, 10, 27, 15, 30, 0);

    [Fact]
    public async Task Migrations_produce_empty_classification_tables()
    {
        await using var harness = await ImportHarness.CreateAsync(postgres);
        await using var context = harness.CreateContext();

        (await context.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
        (await context.CatalogClassifications.CountAsync()).Should().Be(0);
        (await context.ClassificationMatches.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_classification_must_belong_to_a_catalogued_entry()
    {
        // The writer keys everything off a hash it was handed. Without the constraint, a typo or a
        // deleted entry would leave a verdict that no page can ever show and no sweep can find.
        await using var harness = await ImportHarness.CreateAsync(postgres);
        await using var context = harness.CreateContext();

        context.CatalogClassifications.Add(NewClassification());

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task An_entry_can_only_be_classified_once()
    {
        await using var harness = await ImportHarness.CreateAsync(postgres);

        await SeedEntryAsync(harness, Hash);

        await using var context = harness.CreateContext();

        context.CatalogClassifications.Add(NewClassification());
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();
        context.CatalogClassifications.Add(NewClassification());

        // The summary is keyed by the entry's own hash, so "replace, never append" is a property
        // of the table rather than a rule the writer is trusted to keep.
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task One_classifier_claims_an_entry_at_most_once()
    {
        await using var harness = await ImportHarness.CreateAsync(postgres);

        await SeedEntryAsync(harness, Hash);

        await using var context = harness.CreateContext();

        context.CatalogClassifications.Add(NewClassification());
        context.ClassificationMatches.Add(NewMatch());
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();
        context.ClassificationMatches.Add(NewMatch());

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Two_classifiers_may_both_claim_one_entry()
    {
        // Ambiguity is a result, not an error: the unknown queue's second tab exists to show it,
        // so the schema has to be able to hold it.
        await using var harness = await ImportHarness.CreateAsync(postgres);

        await SeedEntryAsync(harness, Hash);

        await using var context = harness.CreateContext();

        context.CatalogClassifications.Add(
            NewClassification(ClassificationConfidence.Ambiguous, matchCount: 2)
        );

        context.ClassificationMatches.Add(NewMatch());
        context.ClassificationMatches.Add(NewMatch("GarminActivityClassifier"));

        await context.SaveChangesAsync();

        await using var reader = harness.CreateContext();

        (await reader.ClassificationMatches.CountAsync(match => match.Hash == Hash)).Should().Be(2);
    }

    [Fact]
    public async Task Enums_are_stored_as_their_names_not_their_ordinals()
    {
        await using var harness = await ImportHarness.CreateAsync(postgres);

        await SeedEntryAsync(harness, Hash);

        await using (var context = harness.CreateContext())
        {
            context.CatalogClassifications.Add(NewClassification());
            context.ClassificationMatches.Add(NewMatch());
            await context.SaveChangesAsync();
        }

        await using var reader = harness.CreateContext();

        // Quoted PascalCase: this repository maps tables to snake_case but leaves columns as the
        // property names, and Postgres folds an unquoted identifier to lowercase.
        var stored = await reader
            .Database.SqlQueryRaw<string>(
                """
                SELECT "Confidence" || '/' || "Source" || '/' || "Span" AS "Value"
                FROM catalog_classifications
                """
            )
            .SingleAsync();

        stored
            .Should()
            .Be(
                "Confident/PolarFlowActivity/Day",
                "DataSource carries the prototype's numbering, and a renumbering must never "
                    + "reinterpret the rows a previous run wrote"
            );
    }

    [Fact]
    public async Task A_timestamp_keeps_the_reading_it_was_given_with_no_zone_attached()
    {
        await using var harness = await ImportHarness.CreateAsync(postgres);

        await SeedEntryAsync(harness, Hash);

        await using (var context = harness.CreateContext())
        {
            context.CatalogClassifications.Add(NewClassification());
            await context.SaveChangesAsync();
        }

        await using var reader = harness.CreateContext();

        var stored = await reader
            .CatalogClassifications.AsNoTracking()
            .Select(classification => classification.Timestamp)
            .SingleAsync();

        // Round-tripped unshifted and still unzoned. Stored as timestamptz it would come back
        // moved by whatever offset the server assumed, which is how a day's data lands on the
        // wrong day.
        stored.Should().Be(Reading);
        stored!.Value.Kind.Should().Be(DateTimeKind.Unspecified);
    }

    [Fact]
    public async Task Dropping_an_entry_takes_its_classification_and_its_matches_with_it()
    {
        await using var harness = await ImportHarness.CreateAsync(postgres);

        await SeedEntryAsync(harness, Hash);

        await using (var context = harness.CreateContext())
        {
            context.CatalogClassifications.Add(NewClassification());
            context.ClassificationMatches.Add(NewMatch());
            await context.SaveChangesAsync();
        }

        await using (var context = harness.CreateContext())
        {
            await context.CatalogEntries.Where(entry => entry.Hash == Hash).ExecuteDeleteAsync();
        }

        await using var reader = harness.CreateContext();

        (await reader.CatalogClassifications.CountAsync()).Should().Be(0);
        (await reader.ClassificationMatches.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task An_unclassified_entry_is_simply_an_entry_with_no_row_here()
    {
        // Which is what makes "never looked at" and "looked at and not recognised" different
        // states rather than one blank verdict covering both.
        await using var harness = await ImportHarness.CreateAsync(postgres);

        await SeedEntryAsync(harness, Hash);
        await SeedEntryAsync(harness, OtherHash);

        await using (var context = harness.CreateContext())
        {
            context.CatalogClassifications.Add(NewClassification());
            await context.SaveChangesAsync();
        }

        await using var reader = harness.CreateContext();

        var unclassified = await reader
            .CatalogEntries.AsNoTracking()
            .Where(entry => entry.Classification == null)
            .Select(entry => entry.Hash)
            .SingleAsync();

        unclassified.Should().Be(OtherHash);
    }

    private static async Task SeedEntryAsync(ImportHarness harness, string hash)
    {
        await using var context = harness.CreateContext();

        context.CatalogEntries.Add(
            new CatalogEntry
            {
                Hash = hash,
                SizeBytes = 42,
                FirstSeenUtc = DateTimeOffset.UtcNow,
            }
        );

        await context.SaveChangesAsync();
    }

    private static CatalogClassification NewClassification(
        ClassificationConfidence confidence = ClassificationConfidence.Confident,
        int matchCount = 1
    ) =>
        new()
        {
            Hash = Hash,
            Confidence = confidence,
            MatchCount = matchCount,
            Source = DataSource.PolarFlowActivity,
            Timestamp = Reading,
            Span = DataSpan.Day,
            SetFingerprint = "0123456789abcdef",
            ClassifiedUtc = DateTimeOffset.UtcNow,
        };

    private static ClassificationMatch NewMatch(
        string classifierId = "PolarFlowActivityClassifier"
    ) =>
        new()
        {
            Hash = Hash,
            ClassifierId = classifierId,
            ClassifierVersion = 1,
            Source = DataSource.PolarFlowActivity,
            Timestamp = Reading,
            Span = DataSpan.Day,
        };
}
