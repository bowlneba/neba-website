using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TaxPayAmountChangeConfiguration : IEntityTypeConfiguration<TaxPayAmountChange>
{
    internal const string TableName = "tax_pay_amount_changes";

    public void Configure(EntityTypeBuilder<TaxPayAmountChange> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_tax_pay_amount_changes_amount_change",
                "(old_amount IS NOT NULL OR new_amount IS NOT NULL) AND (old_amount IS NULL OR old_amount > 0) AND (new_amount IS NULL OR new_amount > 0)");
            table.HasCheckConstraint("ck_tax_pay_amount_changes_entry_count_nonnegative", "entry_count >= 0");
        });

        builder.ConfigureShadowId();

        builder.Property(change => change.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName);
        builder.Property(change => change.TaxYear).IsRequired();
        builder.Property(change => change.OldAmount).HasPrecision(9, 2);
        builder.Property(change => change.NewAmount).HasPrecision(9, 2);
        builder.Property(change => change.EntryCount).IsRequired();
        builder.Property(change => change.ChangedBy).HasMaxLength(64).IsRequired();
        builder.Property(change => change.ChangedByName).HasMaxLength(256).IsRequired();
        builder.Property(change => change.ChangedAtUtc).IsRequired();

        builder.HasIndex(change => new { change.TaxYear, change.BowlerId, change.ChangedAtUtc });

        // Restrict, so a bowler with pay history can never be deleted. Rows outlive a removed pay row.
        builder.HasOne<Bowler>()
            .WithMany()
            .HasForeignKey(change => change.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
