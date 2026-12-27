using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Database.Converters;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class SideCutConfiguration
    : IEntityTypeConfiguration<SideCut>
{
    internal const string ForeignKey = "side_cut_id";
    public void Configure(EntityTypeBuilder<SideCut> builder)
    {
        builder.ToTable("side_cuts", AppDbContext.DefaultSchema);

        builder.ConfigureShadowId();

        builder.Property(sideCut => sideCut.Id)
            .IsUlid();

        builder.HasAlternateKey(sideCut => sideCut.Id);

        builder.Property(sideCut => sideCut.Name)
            .HasMaxLength(31)
            .IsRequired();

        builder.HasIndex(sideCut => sideCut.Name)
            .IsUnique();

        builder.Property(sideCut => sideCut.Abbreviation)
            .HasColumnName("abbreviation")
            .HasMaxLength(3)
            .IsRequired();

        builder.HasIndex(sideCut => sideCut.Abbreviation)
            .IsUnique();

        builder.Property(sideCut => sideCut.DisplayOrder)
            .IsRequired();

        builder.Property(sideCut => sideCut.Indicator)
            .HasColumnName("color_indicator")
            .HasConversion<ColorConverter>()
            .IsRequired();

        builder.Property(sideCut => sideCut.LogicalOperator)
            .IsRequired();

        builder.Property(sideCut => sideCut.Active)
            .IsRequired();

        builder.HasMany(sideCut => sideCut.CriteriaGroups)
            .WithOne(group => group.SideCut)
            .HasForeignKey(ForeignKey)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}