using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class BowlerTaxDifferenceConfiguration : IEntityTypeConfiguration<BowlerTaxDifference>
{
    public void Configure(EntityTypeBuilder<BowlerTaxDifference> builder)
    {
        builder.ToTable("bowler_tax_differences", AppDbContext.FinancialSchema);
        builder.ConfigureShadowId();

        builder.Property(difference => difference.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName);
        builder.Property(difference => difference.Field).IsRequired();
        builder.Property(difference => difference.FirstSeenAtUtc).IsRequired();
        builder.Property(difference => difference.AlertedAtUtc);

        builder.HasIndex(difference => new { difference.BowlerId, difference.Field }).IsUnique();
    }
}
