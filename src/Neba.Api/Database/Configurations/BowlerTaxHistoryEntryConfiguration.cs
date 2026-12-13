using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class BowlerTaxHistoryEntryConfiguration : IEntityTypeConfiguration<BowlerTaxHistoryEntry>
{
    public void Configure(EntityTypeBuilder<BowlerTaxHistoryEntry> builder)
    {
        builder.ToTable("bowler_tax_history", AppDbContext.FinancialSchema);
        builder.ConfigureShadowId();

        builder.Property(entry => entry.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName);
        builder.Property(entry => entry.Action).IsRequired();
        builder.Property(entry => entry.Reason).HasMaxLength(500).IsRequired();
        builder.Property(entry => entry.PerformedBy).HasMaxLength(64).IsRequired();
        builder.Property(entry => entry.PerformedByName).HasMaxLength(256).IsRequired();
        builder.Property(entry => entry.PerformedAtUtc).IsRequired();
    }
}
