using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class PointsListOverrideConfiguration
    : IEntityTypeConfiguration<PointsListOverride>
{
    public void Configure(EntityTypeBuilder<PointsListOverride> builder)
    {
        builder.ToTable("series_points_list_overrides", AppDbContext.DefaultSchema, table =>
            table.HasCheckConstraint(
                "ck_series_points_list_overrides_points",
                "points IS NULL OR points > 0"));

        builder.ConfigureShadowId();

        builder.Property(pick => pick.Id)
            .IsUlid();

        builder.HasAlternateKey(pick => pick.Id);

        // series_id int -> series.id, cascade (set in SeriesConfiguration).
        builder.Property<int>(SeriesConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(pick => pick.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName)
            .IsRequired();

        builder.HasOne(pick => pick.Bowler)
            .WithMany()
            .HasForeignKey(pick => pick.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(pick => pick.Kind)
            .IsRequired();

        builder.Property(pick => pick.Points);

        builder.Property(pick => pick.Reason)
            .HasMaxLength(StageOverrideConfiguration.ReasonMaxLength)
            .IsRequired();

        builder.Property(pick => pick.CreatedBy)
            .HasMaxLength(StageOverrideConfiguration.CreatedByMaxLength)
            .IsRequired();

        builder.Property(pick => pick.CreatedAt)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(pick => pick.Applied)
            .IsRequired();

        builder.HasIndex(SeriesConfiguration.ForeignKeyName, nameof(PointsListOverride.BowlerId))
            .IsUnique();
    }
}
