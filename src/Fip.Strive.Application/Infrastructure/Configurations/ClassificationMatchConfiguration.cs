using Fip.Strive.Application.Features.Classification.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fip.Strive.Application.Infrastructure.Configurations;

public class ClassificationMatchConfiguration : IEntityTypeConfiguration<ClassificationMatch>
{
    public void Configure(EntityTypeBuilder<ClassificationMatch> builder)
    {
        builder.ToTable("classification_matches");

        // One classifier claims one entry at most once. A re-run replaces the row rather than
        // adding to it, so there is no history here and no surrogate key to carry one.
        builder.HasKey(match => new { match.Hash, match.ClassifierId });

        builder.Property(match => match.Hash).HasMaxLength(Sha256HexLength);

        builder.Property(match => match.ClassifierId).HasMaxLength(128);

        builder
            .Property(match => match.Source)
            .HasConversion<string>()
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(match => match.Span).HasConversion<string>().HasMaxLength(16).IsRequired();

        builder.Property(match => match.Timestamp).HasColumnType("timestamp without time zone");

        // The sweep: which entries did this classifier claim, at which version.
        builder.HasIndex(match => new { match.ClassifierId, match.ClassifierVersion });

        builder
            .HasOne(match => match.Classification)
            .WithMany(classification => classification.Matches)
            .HasForeignKey(match => match.Hash)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private const int Sha256HexLength = 64;
}
