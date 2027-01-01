using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class SidePrizeFundPlaceConfiguration
    : IEntityTypeConfiguration<SidePrizeFundPlace>
{
    public void Configure(EntityTypeBuilder<SidePrizeFundPlace> builder)
    {
        // Financial: holds 1099 amounts.
        builder.ToTable("side_prize_fund_places", AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_side_prize_fund_places_place", "place >= 1");
            table.HasCheckConstraint("ck_side_prize_fund_places_amount", "amount > 0");
        });

        builder.ConfigureShadowId();

        builder.Property(row => row.Id)
            .IsUlid();

        builder.HasAlternateKey(row => row.Id);

        builder.Property<int>(SidePrizeFundConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(row => row.Place)
            .IsRequired();

        builder.Property(row => row.Amount)
            .HasPrecision(7, 2)
            .IsRequired();

        builder.HasIndex(SidePrizeFundConfiguration.ForeignKeyName, nameof(SidePrizeFundPlace.Place))
            .IsUnique();
    }
}
