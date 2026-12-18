using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TaxPayAmountConfiguration : IEntityTypeConfiguration<TaxPayAmount>
{
    internal const string TableName = "tax_pay_amounts";

    public void Configure(EntityTypeBuilder<TaxPayAmount> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_tax_pay_amounts_amount_positive", "amount > 0");
            table.HasCheckConstraint("ck_tax_pay_amounts_entry_count_when_set_nonnegative", "entry_count_when_set >= 0");
            table.HasCheckConstraint(
                "ck_tax_pay_amounts_tax_year_range",
                $"tax_year BETWEEN {TaxYear.MinYear} AND {TaxYear.MaxYear}");
        });

        builder.ConfigureShadowId();

        builder.Property(pay => pay.Id).IsUlid();
        builder.HasAlternateKey(pay => pay.Id);

        builder.Property(pay => pay.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName);
        builder.Property(pay => pay.TaxYear).IsRequired();
        builder.Property(pay => pay.Amount).HasPrecision(9, 2).IsRequired();
        builder.Property(pay => pay.EntryCountWhenSet).IsRequired();
        builder.Property(pay => pay.EnteredBy).HasMaxLength(64).IsRequired();
        builder.Property(pay => pay.EnteredByName).HasMaxLength(256).IsRequired();
        builder.Property(pay => pay.EnteredAtUtc).IsRequired();

        // As Bowler.Version.
        builder.Property(pay => pay.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        // The year leads: every read is one year's rows. One row per bowler per year.
        builder.HasIndex(pay => new { pay.TaxYear, pay.BowlerId }).IsUnique();

        builder.HasOne<Bowler>()
            .WithMany()
            .HasForeignKey(pay => pay.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
