using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class SidePrizeFundWinnerConfiguration
    : IEntityTypeConfiguration<SidePrizeFundWinner>
{
    public void Configure(EntityTypeBuilder<SidePrizeFundWinner> builder)
    {
        // Financial: holds 1099 amounts.
        builder.ToTable("side_prize_fund_winners", AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_side_prize_fund_winners_place", "place >= 1");
            table.HasCheckConstraint("ck_side_prize_fund_winners_amount", "amount > 0");
        });

        builder.ConfigureShadowId();

        builder.Property(row => row.Id)
            .IsUlid();

        builder.HasAlternateKey(row => row.Id);

        builder.Property<int>(SidePrizeFundConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(row => row.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(row => row.Place)
            .IsRequired();

        builder.Property(row => row.Amount)
            .HasPrecision(7, 2)
            .IsRequired();

        builder.Property(row => row.IsScholarship)
            .IsRequired();

        // NoAction: a prize is money history, so deleting a bowler must not remove it.
        builder.HasOne(row => row.Bowler)
            .WithMany()
            .HasForeignKey(row => row.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(SidePrizeFundConfiguration.ForeignKeyName, nameof(SidePrizeFundWinner.BowlerId))
            .IsUnique();

        builder.HasIndex(row => row.BowlerId);
    }
}
