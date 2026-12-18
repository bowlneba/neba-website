using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TaxPayYearConfiguration : IEntityTypeConfiguration<TaxPayYear>
{
    internal const string TableName = "tax_pay_years";

    public void Configure(EntityTypeBuilder<TaxPayYear> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema, table =>
            table.HasCheckConstraint(
                "ck_tax_pay_years_tax_year_range",
                $"tax_year BETWEEN {TaxYear.MinYear} AND {TaxYear.MaxYear}"));

        // Keyed by the year, never generated. A second simultaneous mark hits this key.
        builder.HasKey(year => year.TaxYear);
        builder.Property(year => year.TaxYear).ValueGeneratedNever();

        builder.Property(year => year.CompletedBy).HasMaxLength(64).IsRequired();
        builder.Property(year => year.CompletedByName).HasMaxLength(256).IsRequired();
        builder.Property(year => year.CompletedAtUtc).IsRequired();
    }
}
