using System.Linq.Expressions;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TaxReturnConfiguration : IEntityTypeConfiguration<TaxReturn>
{
    internal const string TableName = "tax_returns";

    // A live return holds its bowler's (and SSN's) place for the form and year. Copies TaxReturnStatus.IsLive.
    private static readonly string LiveFilter =
        $"status NOT IN ({TaxReturnStatus.Rejected.Value}, {TaxReturnStatus.Discarded.Value})";

    public void Configure(EntityTypeBuilder<TaxReturn> builder)
    {
        builder.ToTable(TableName, AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint(
                "ck_tax_returns_amounts",
                "total_amount > 0 AND total_amount = tournament_prize_money + series_payouts + pay");

            table.HasCheckConstraint(
                "ck_tax_returns_vendor_ids",
                $"status NOT IN ({TaxReturnStatus.Prepared.Value}, {TaxReturnStatus.Filing.Value}, " +
                $"{TaxReturnStatus.Filed.Value}, {TaxReturnStatus.Accepted.Value}, {TaxReturnStatus.Rejected.Value}) " +
                "OR (submission_id IS NOT NULL AND record_id IS NOT NULL)");

            table.HasCheckConstraint(
                "ck_tax_returns_filed_by",
                $"status NOT IN ({TaxReturnStatus.Filing.Value}, {TaxReturnStatus.Filed.Value}, " +
                $"{TaxReturnStatus.Accepted.Value}, {TaxReturnStatus.Rejected.Value}) " +
                "OR filed_filing_id IS NOT NULL OR sent_outside_at_utc IS NOT NULL");
        });

        builder.ConfigureShadowId();

        builder.Property(taxReturn => taxReturn.Id).IsUlid();
        builder.HasAlternateKey(taxReturn => taxReturn.Id);

        builder.Property(taxReturn => taxReturn.Form).IsRequired();
        builder.Property(taxReturn => taxReturn.TaxYear).IsRequired();
        builder.Property(taxReturn => taxReturn.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName);

        builder.Property(taxReturn => taxReturn.Status).IsRequired();
        builder.Property(taxReturn => taxReturn.StatusChangedAtUtc).IsRequired();
        builder.Property(taxReturn => taxReturn.StatusCheckedAtUtc);

        ConfigureSentValues(builder);

        builder.Property(taxReturn => taxReturn.SsnHash)
            .HasMaxLength(EncryptedValueConfiguration.HashLength)
            .IsFixedLength()
            .IsRequired();
        builder.Property(taxReturn => taxReturn.AddressOverrideReason).HasMaxLength(TaxReturn.MaxAddressReasonLength);

        builder.Property(taxReturn => taxReturn.PreparedFilingId)
            .HasColumnName("prepared_filing_id").HasMaxLength(26).IsFixedLength();
        builder.Property(taxReturn => taxReturn.FiledFilingId)
            .HasColumnName("filed_filing_id").HasMaxLength(26).IsFixedLength();
        builder.Property(taxReturn => taxReturn.DiscardedFilingId)
            .HasColumnName("discarded_filing_id").HasMaxLength(26).IsFixedLength();
        builder.Property(taxReturn => taxReturn.SentOutsideAtUtc);

        builder.Property(taxReturn => taxReturn.SubmissionId).HasMaxLength(TaxReturn.MaxVendorIdLength);
        builder.Property(taxReturn => taxReturn.RecordId).HasMaxLength(TaxReturn.MaxVendorIdLength);
        builder.Property(taxReturn => taxReturn.ErrorCode).HasMaxLength(TaxReturn.MaxErrorCodeLength);
        builder.Property(taxReturn => taxReturn.ErrorField).HasMaxLength(TaxReturn.MaxErrorFieldLength);

        builder.Property(taxReturn => taxReturn.DeliveryMethod).IsRequired();
        builder.Property(taxReturn => taxReturn.OnlineAccessStatus);
        builder.Property(taxReturn => taxReturn.ConsentStatus);
        builder.Property(taxReturn => taxReturn.ConsentCheckedAtUtc);

        builder.Property(taxReturn => taxReturn.MailFilingId)
            .HasColumnName("mail_filing_id").HasMaxLength(26).IsFixedLength();
        builder.Property(taxReturn => taxReturn.MailRequestedAtUtc);
        builder.Property(taxReturn => taxReturn.MailOrderedAtUtc);
        builder.Property(taxReturn => taxReturn.MailingStatus);

        builder.Property(taxReturn => taxReturn.EarningsChangedAtUtc);
        builder.Property(taxReturn => taxReturn.EarningsChangedAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.CorrectedTotal).HasPrecision(9, 2);
        builder.Property(taxReturn => taxReturn.CorrectedBy).HasMaxLength(64);
        builder.Property(taxReturn => taxReturn.CorrectedAtUtc);

        builder.Property(taxReturn => taxReturn.RejectedAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.StuckAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.UnknownStatusAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.MailFailedAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.FoundSentAlertedAtUtc);
        builder.Property(taxReturn => taxReturn.ResetAtUtc);
        builder.Property(taxReturn => taxReturn.ResetAlertedAtUtc);

        // As Bowler.Version.
        builder.Property(taxReturn => taxReturn.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        builder.HasIndex(taxReturn => new { taxReturn.Form, taxReturn.TaxYear, taxReturn.BowlerId })
            .IsUnique()
            .HasFilter(LiveFilter);
        builder.HasIndex(taxReturn => new { taxReturn.Form, taxReturn.TaxYear, taxReturn.SsnHash })
            .IsUnique()
            .HasFilter(LiveFilter);
        builder.HasIndex(taxReturn => new { taxReturn.Form, taxReturn.TaxYear, taxReturn.Status });
        builder.HasIndex(taxReturn => taxReturn.RecordId)
            .IsUnique()
            .HasFilter("record_id IS NOT NULL");
        builder.HasIndex(taxReturn => taxReturn.SubmissionId);

        builder.HasOne<Bowler>()
            .WithMany()
            .HasForeignKey(taxReturn => taxReturn.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Restrict);

        HasFiling(builder, taxReturn => taxReturn.PreparedFilingId);
        HasFiling(builder, taxReturn => taxReturn.FiledFilingId);
        HasFiling(builder, taxReturn => taxReturn.DiscardedFilingId);
        HasFiling(builder, taxReturn => taxReturn.MailFilingId);
    }

    // What was sent, as text. Complex properties, not navigations, and not HasAddress (which requires coordinates).
    private static void ConfigureSentValues(EntityTypeBuilder<TaxReturn> builder)
    {
        builder.ComplexProperty(taxReturn => taxReturn.RecipientName, name =>
        {
            name.Property(n => n.FirstName)
                .HasColumnName("recipient_first_name").HasMaxLength(RecipientName.MaxPartLength).IsRequired();
            name.Property(n => n.LastName)
                .HasColumnName("recipient_last_name").HasMaxLength(RecipientName.MaxPartLength).IsRequired();
            name.Property(n => n.Suffix)
                .HasColumnName("recipient_suffix").HasMaxLength(7);
        });

        builder.ComplexProperty(taxReturn => taxReturn.RecipientAddress, address =>
        {
            address.Property(a => a.Street)
                .HasColumnName("recipient_street").HasMaxLength(RecipientAddress.MaxStreetLength).IsRequired();
            address.Property(a => a.Unit)
                .HasColumnName("recipient_unit").HasMaxLength(RecipientAddress.MaxUnitLength);
            address.Property(a => a.City)
                .HasColumnName("recipient_city").HasMaxLength(RecipientAddress.MaxCityLength).IsRequired();
            address.Property(a => a.Region)
                .HasColumnName("recipient_region").HasMaxLength(RecipientAddress.RegionLength).IsFixedLength().IsRequired();
            address.Property(a => a.PostalCode)
                .HasColumnName("recipient_postal_code").HasMaxLength(RecipientAddress.MaxPostalCodeLength).IsRequired();
        });

        // As EmailAddressConfiguration's length.
        builder.Property(taxReturn => taxReturn.RecipientEmail).HasMaxLength(255);

        builder.ComplexProperty(taxReturn => taxReturn.Amounts, amounts =>
        {
            amounts.Property(a => a.TournamentPrizeMoney)
                .HasColumnName("tournament_prize_money").HasPrecision(9, 2).IsRequired();
            amounts.Property(a => a.SeriesPayouts)
                .HasColumnName("series_payouts").HasPrecision(9, 2).IsRequired();
            amounts.Property(a => a.Pay)
                .HasColumnName("pay").HasPrecision(9, 2).IsRequired();
            amounts.Property(a => a.Total)
                .HasColumnName("total_amount").HasPrecision(9, 2).IsRequired();
        });
    }

    private static void HasFiling(EntityTypeBuilder<TaxReturn> builder, Expression<Func<TaxReturn, object?>> foreignKey)
        => builder.HasOne<TaxFiling>()
            .WithMany()
            .HasForeignKey(foreignKey)
            .HasPrincipalKey(filing => filing.Id)
            .OnDelete(DeleteBehavior.Restrict);
}