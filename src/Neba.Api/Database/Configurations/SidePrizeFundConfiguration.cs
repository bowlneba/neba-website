using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class SidePrizeFundConfiguration
    : IEntityTypeConfiguration<SidePrizeFund>
{
    internal const string ForeignKeyName = "side_prize_fund_id";

    public void Configure(EntityTypeBuilder<SidePrizeFund> builder)
    {
        // Financial: holds 1099 amounts.
        builder.ToTable("side_prize_funds", AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint(
                "ck_side_prize_funds_has_rule",
                "minimum_age IS NOT NULL OR maximum_age IS NOT NULL OR gender IS NOT NULL");
            table.HasCheckConstraint("ck_side_prize_funds_neba_money", "neba_money >= 0");
            // A check passes when its expression is null, so a missing age is allowed.
            table.HasCheckConstraint(
                "ck_side_prize_funds_ages", "minimum_age > 0 AND maximum_age > 0 AND minimum_age <= maximum_age");
        });

        builder.ConfigureShadowId();

        builder.Property(fund => fund.Id)
            .IsUlid();

        builder.HasAlternateKey(fund => fund.Id);

        builder.Property(fund => fund.TournamentId)
            .IsUlid("tournament_id")
            .IsRequired();

        builder.Property(fund => fund.Name)
            .HasMaxLength(SidePrizeFund.MaximumNameLength)
            .IsRequired();

        builder.Property(fund => fund.MinimumAge);
        builder.Property(fund => fund.MaximumAge);

        builder.Property(fund => fund.Gender)
            .HasMaxLength(1);

        builder.Property(fund => fund.NebaMoney)
            .HasPrecision(7, 2)
            .IsRequired();

        builder.Ignore(fund => fund.Total);

        builder.HasOne<Tournament>()
            .WithMany()
            .HasForeignKey(fund => fund.TournamentId)
            .HasPrincipalKey(tournament => tournament.Id)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(fund => new { fund.TournamentId, fund.Name })
            .IsUnique();

        builder.HasMany(fund => fund.Contributions)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(fund => fund.Contributions)
            .HasField("_contributions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(fund => fund.Places)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(fund => fund.Places)
            .HasField("_places")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(fund => fund.Winners)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(fund => fund.Winners)
            .HasField("_winners")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
