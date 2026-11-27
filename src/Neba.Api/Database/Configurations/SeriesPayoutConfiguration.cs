using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class SeriesPayoutConfiguration
    : IEntityTypeConfiguration<SeriesPayout>
{
    public void Configure(EntityTypeBuilder<SeriesPayout> builder)
    {
        builder.ToTable("series_payouts", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_series_payouts_position_positive", "position > 0");
            table.HasCheckConstraint("ck_series_payouts_amount_not_negative", "amount >= 0");
        });

        // series_id int -> series.id, ClientCascade (set in SeriesConfiguration).
        builder.Property<int>(SeriesConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(payout => payout.Position)
            .ValueGeneratedNever();

        // Keyed by position, not bowler: a replacement moves the row to another bowler.
        builder.HasKey(SeriesConfiguration.ForeignKeyName, nameof(SeriesPayout.Position));

        builder.Property(payout => payout.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName)
            .IsRequired();

        builder.HasOne(payout => payout.Bowler)
            .WithMany()
            .HasForeignKey(payout => payout.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Restrict);

        // One payout per bowler per Series.
        builder.HasIndex(SeriesConfiguration.ForeignKeyName, nameof(SeriesPayout.BowlerId))
            .IsUnique();

        // Bowler delete and merge lookups.
        builder.HasIndex(payout => payout.BowlerId);

        builder.Property(payout => payout.Amount)
            .HasPrecision(7, 2)
            .IsRequired();
    }
}
