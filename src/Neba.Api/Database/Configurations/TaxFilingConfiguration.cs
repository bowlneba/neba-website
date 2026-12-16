using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TaxFilingConfiguration : IEntityTypeConfiguration<TaxFiling>
{
    internal const string TableName = "tax_filings";

    public void Configure(EntityTypeBuilder<TaxFiling> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema);

        builder.ConfigureShadowId();

        builder.Property(filing => filing.Id).IsUlid();
        builder.HasAlternateKey(filing => filing.Id);

        builder.Property(filing => filing.Form).IsRequired();
        builder.Property(filing => filing.TaxYear).IsRequired();
        builder.Property(filing => filing.Kind).IsRequired();
        builder.Property(filing => filing.State).IsRequired();
        builder.Property(filing => filing.RequestedBy).HasMaxLength(64).IsRequired();
        builder.Property(filing => filing.RequestedByName).HasMaxLength(256).IsRequired();
        builder.Property(filing => filing.TwoFactorAcceptedAtUtc).IsRequired();
        builder.Property(filing => filing.RequestedAtUtc).IsRequired();
        builder.Property(filing => filing.StartedAtUtc);
        builder.Property(filing => filing.CompletedAtUtc);
        builder.Property(filing => filing.ReturnCount).IsRequired();
        // A filing totals many returns, so it is wider than one return's numeric(9,2).
        builder.Property(filing => filing.TotalAmount).HasPrecision(11, 2).IsRequired();
        builder.Property(filing => filing.FailureCode);
        builder.Property(filing => filing.AlertedAtUtc);

        // As Bowler.Version.
        builder.Property(filing => filing.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();
    }
}
