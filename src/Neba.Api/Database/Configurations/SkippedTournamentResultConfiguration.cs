using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

/// <summary>
/// Skipped Software result rows, by the Software's bowler id. No bowler FK (BowlerForeignKeyInventoryTests stays
/// unchanged). Dropped at Software sunset.
/// </summary>
internal sealed class SkippedTournamentResultConfiguration
    : IEntityTypeConfiguration<SkippedTournamentResult>
{
    public void Configure(EntityTypeBuilder<SkippedTournamentResult> builder)
    {
        builder.ToTable("skipped_tournament_results", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_skipped_tournament_results_row_count_positive", "row_count > 0");
            table.HasCheckConstraint("ck_skipped_tournament_results_prize_money_not_negative", "software_prize_money >= 0");
        });

        // tournament_id int -> tournaments.id, cascade (set in TournamentConfiguration).
        builder.Property<int>(TournamentConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(skipped => skipped.LegacyBowlerId)
            .ValueGeneratedNever();

        // One row per Software bowler per tournament. Update in place; never delete and re-add a key in one save.
        builder.HasKey(TournamentConfiguration.ForeignKeyName, nameof(SkippedTournamentResult.LegacyBowlerId));

        builder.Property(skipped => skipped.Reason)
            .IsRequired();

        builder.Property(skipped => skipped.RowCount)
            .IsRequired();

        builder.Property(skipped => skipped.SoftwarePrizeMoney)
            .HasPrecision(9, 2)
            .IsRequired();

        builder.Property(skipped => skipped.RemovedScholarship);

        builder.Property(skipped => skipped.ErrorCode)
            .HasMaxLength(SkippedTournamentResult.ErrorCodeMaxLength);
    }
}