using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TournamentSidePrizeConfiguration
    : IEntityTypeConfiguration<TournamentSidePrize>
{
    public void Configure(EntityTypeBuilder<TournamentSidePrize> builder)
    {
        // The numbers are SidePrizeKind and BallPrizeReason values.
        // Kinds: 1 high qualifier, 2 high side cut, 3 ball, 4 title entry cash, 5 unused entry.
        builder.ToTable("tournament_side_prizes", AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_tournament_side_prizes_kind_known", "kind IN (1, 2, 3, 4, 5)");
            table.HasCheckConstraint("ck_tournament_side_prizes_ball_reason_known", "ball_reason IN (1, 2, 3)");
            table.HasCheckConstraint(
                "ck_tournament_side_prizes_ball_reason_for_ball", "(kind = 3) = (ball_reason IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_tournament_side_prizes_amount_for_cash",
                "CASE WHEN kind = 3 THEN amount IS NULL ELSE amount IS NOT NULL AND amount > 0 END");
            // Title entry cash (4) goes either way: the domain decides by team size.
            table.HasCheckConstraint(
                "ck_tournament_side_prizes_counts_as_earnings",
                "(kind NOT IN (2, 5) OR counts_as_earnings) AND (kind NOT IN (1, 3) OR NOT counts_as_earnings)");
            // Only a prize that counts has its own SMART mark; the others follow the result's.
            table.HasCheckConstraint(
                "ck_tournament_side_prizes_scholarship_only_when_counted",
                "NOT is_scholarship OR counts_as_earnings");
        });

        builder.ConfigureShadowId();

        builder.Property(prize => prize.Id)
            .IsUlid();

        builder.HasAlternateKey(prize => prize.Id);

        builder.Property<int>(TournamentPrizeListConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(prize => prize.Kind)
            .IsRequired();

        builder.Property(prize => prize.BallReason);

        builder.Property(prize => prize.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(prize => prize.Amount)
            .HasPrecision(6, 2);

        builder.Property(prize => prize.CountsAsEarnings)
            .IsRequired();

        builder.Property(prize => prize.IsScholarship)
            .IsRequired()
            .HasDefaultValue(false);

        // NoAction: a prize is money history, so deleting a bowler must not remove it.
        builder.HasOne(prize => prize.Bowler)
            .WithMany()
            .HasForeignKey(prize => prize.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.NoAction);

        // The filtered indexes below cover only some rows, so both foreign keys keep their own.
        builder.HasIndex(TournamentPrizeListConfiguration.ForeignKeyName)
            .HasDatabaseName("ix_tournament_side_prizes_tournament_prize_list_id");

        builder.HasIndex(prize => prize.BowlerId)
            .HasDatabaseName("ix_tournament_side_prizes_bowler_id");

        builder.HasIndex(
                TournamentPrizeListConfiguration.ForeignKeyName,
                nameof(TournamentSidePrize.BowlerId),
                nameof(TournamentSidePrize.Kind))
            .IsUnique()
            .HasFilter("kind IN (1, 2, 4, 5)")
            .HasDatabaseName("ix_tournament_side_prizes_list_bowler_cash_kind");

        // Ball index: covers first out and raffle only. The domain also refuses two "Other" balls for one bowler.
        builder.HasIndex(
                TournamentPrizeListConfiguration.ForeignKeyName,
                nameof(TournamentSidePrize.BowlerId),
                nameof(TournamentSidePrize.BallReason))
            .IsUnique()
            .HasFilter("ball_reason IN (1, 2)")
            .HasDatabaseName("ix_tournament_side_prizes_list_bowler_ball_reason");
    }
}
