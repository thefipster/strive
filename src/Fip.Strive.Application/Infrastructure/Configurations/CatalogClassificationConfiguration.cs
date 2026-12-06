using Fip.Strive.Application.Features.Classification.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fip.Strive.Application.Infrastructure.Configurations;

public class CatalogClassificationConfiguration : IEntityTypeConfiguration<CatalogClassification>
{
    public void Configure(EntityTypeBuilder<CatalogClassification> builder)
    {
        builder.ToTable("catalog_classifications");

        // The entry's own hash, which makes one classification per entry true by construction
        // rather than by a unique index someone could drop.
        builder.HasKey(classification => classification.Hash);

        builder.Property(classification => classification.Hash).HasMaxLength(Sha256HexLength);

        // Enums persist as their names throughout this schema: readable in psql, and inserting a
        // member cannot reinterpret existing rows.
        builder
            .Property(classification => classification.Confidence)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder
            .Property(classification => classification.Source)
            .HasConversion<string>()
            .HasMaxLength(64);

        builder
            .Property(classification => classification.Span)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        // Deliberately "timestamp", not "timestamptz". These are wall-clock readings of what the
        // vendor wrote, with no zone to speak of — see ProbeDates. Step 4 resolves them against a
        // subject's timezone; storing them as instants here would mean inventing an offset.
        builder
            .Property(classification => classification.Timestamp)
            .HasColumnType("timestamp without time zone");

        builder
            .Property(classification => classification.SetFingerprint)
            .HasMaxLength(32)
            .IsRequired();

        // The unknown and ambiguous queues.
        builder.HasIndex(classification => classification.Confidence);

        // The coverage matrix's per-source counts.
        builder.HasIndex(classification => classification.Source);

        // The invalidation sweep's "decided by a set that no longer exists" predicate.
        builder.HasIndex(classification => classification.SetFingerprint);

        builder
            .HasOne(classification => classification.Entry)
            .WithOne(entry => entry.Classification)
            .HasForeignKey<CatalogClassification>(classification => classification.Hash)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private const int Sha256HexLength = 64;
}
