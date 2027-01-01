using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class SidePrizeFundContributionConfiguration
    : IEntityTypeConfiguration<SidePrizeFundContribution>
{
    public void Configure(EntityTypeBuilder<SidePrizeFundContribution> builder)
    {
        // Financial: holds 1099 amounts.
        builder.ToTable("side_prize_fund_contributions", AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_side_prize_fund_contributions_amount", "amount > 0");
        });

        builder.ConfigureShadowId();

        builder.Property(row => row.Id)
            .IsUlid();

        builder.HasAlternateKey(row => row.Id);

        builder.Property<int>(SidePrizeFundConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(row => row.SponsorId)
            .IsUlid(SponsorConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(row => row.Amount)
            .HasPrecision(7, 2)
            .IsRequired();

        // NoAction: the line is money history, so deleting a sponsor must not remove it.
        builder.HasOne(row => row.Sponsor)
            .WithMany()
            .HasForeignKey(row => row.SponsorId)
            .HasPrincipalKey(sponsor => sponsor.Id)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(SidePrizeFundConfiguration.ForeignKeyName, nameof(SidePrizeFundContribution.SponsorId))
            .IsUnique();

        builder.HasIndex(row => row.SponsorId);
    }
}
