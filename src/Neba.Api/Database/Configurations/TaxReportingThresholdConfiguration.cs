using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

/// <summary>Seeded reference data. A new year gets a row in a new migration once the IRS sets it.</summary>
internal sealed class TaxReportingThresholdConfiguration
    : IEntityTypeConfiguration<TaxReportingThreshold>
{
    internal const string TableName = "tax_reporting_thresholds";

    public void Configure(EntityTypeBuilder<TaxReportingThreshold> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_tax_reporting_thresholds_amount_positive", "amount > 0");
            table.HasCheckConstraint(
                "ck_tax_reporting_thresholds_tax_year_range",
                $"tax_year BETWEEN {TaxYear.MinYear} AND {TaxYear.MaxYear}");
        });

        // Keyed by the year, with no shadow id (as BowlerSsnConfiguration). Never generated: an int key is identity by default.
        builder.HasKey(threshold => threshold.TaxYear);

        builder.Property(threshold => threshold.TaxYear)
            .ValueGeneratedNever();

        builder.Property(threshold => threshold.Amount)
            .HasPrecision(9, 2)
            .IsRequired();

        // The repo's first HasData. Anonymous objects, because the entity has no public constructor.
        builder.HasData(
            new { TaxYear = 2025, Amount = 600m },
            new { TaxYear = 2026, Amount = 2000m });
    }
}