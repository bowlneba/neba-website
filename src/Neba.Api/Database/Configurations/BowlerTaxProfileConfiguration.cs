using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class BowlerTaxProfileConfiguration : IEntityTypeConfiguration<BowlerTaxProfile>
{
    public void Configure(EntityTypeBuilder<BowlerTaxProfile> builder)
    {
        builder.ToTable("bowler_tax_profiles", AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_bowler_tax_profiles_attempts_used_range", "attempts_used BETWEEN 0 AND 3");
            table.HasCheckConstraint(
                "ck_bowler_tax_profiles_pending_request",
                $"status <> {TinStatus.Pending.Value} OR (request_id IS NOT NULL AND pair_hash IS NOT NULL AND last_attempt_at_utc IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_bowler_tax_profiles_verified",
                $"status NOT IN ({TinStatus.Verified.Value}, {TinStatus.ManuallyVerified.Value}) OR " +
                $"(owner = {NameOwner.Website.Value} AND verified_at_utc IS NOT NULL AND verified_by IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_bowler_tax_profiles_manual_reason",
                $"status <> {TinStatus.ManuallyVerified.Value} OR verification_reason IS NOT NULL");
        });

        builder.ConfigureShadowId();

        builder.Property(profile => profile.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName);
        builder.HasAlternateKey(profile => profile.BowlerId);

        builder.HasOne<Bowler>()
            .WithOne()
            .HasForeignKey<BowlerTaxProfile>(profile => profile.BowlerId)
            .HasPrincipalKey<Bowler>(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(profile => profile.Owner).IsRequired();
        builder.Property(profile => profile.Status).IsRequired();
        builder.Property(profile => profile.FailedBeforeCheck).IsRequired();
        builder.Property(profile => profile.PairHash)
            .HasMaxLength(EncryptedValueConfiguration.HashLength)
            .IsFixedLength();
        builder.Property(profile => profile.SsnHash)
            .HasMaxLength(EncryptedValueConfiguration.HashLength)
            .IsFixedLength();
        builder.Property(profile => profile.AttemptsUsed).IsRequired();
        builder.Property(profile => profile.LastAttemptAtUtc);
        builder.Property(profile => profile.RequestId);
        builder.HasIndex(profile => profile.RequestId).IsUnique().AreNullsDistinct();
        builder.Property(profile => profile.SubmissionId).HasMaxLength(50);
        builder.Property(profile => profile.RecordId).HasMaxLength(50);
        builder.Property(profile => profile.LastErrorCode).HasMaxLength(40);
        builder.Property(profile => profile.VerifiedAtUtc);
        builder.Property(profile => profile.VerifiedBy).HasMaxLength(64);
        builder.Property(profile => profile.VerifiedByName).HasMaxLength(256);
        builder.Property(profile => profile.VerificationReason).HasMaxLength(500);

        // As Bowler.Version.
        builder.Property(profile => profile.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        builder.HasMany(profile => profile.History)
            .WithOne()
            .HasForeignKey(entry => entry.BowlerId)
            .HasPrincipalKey(profile => profile.BowlerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(profile => profile.History)
            .HasField("_history")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(profile => profile.Differences)
            .WithOne()
            .HasForeignKey(difference => difference.BowlerId)
            .HasPrincipalKey(profile => profile.BowlerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(profile => profile.Differences)
            .HasField("_differences")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}