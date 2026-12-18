using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TournamentConfiguration
    : IEntityTypeConfiguration<Tournament>
{
    internal const string ForeignKeyName = "tournament_id";

    public void Configure(EntityTypeBuilder<Tournament> builder)
    {
        builder.ToTable("tournaments", AppDbContext.DefaultSchema, table =>
            // TEMPORARY: remove when registrations move to the website.
            // See docs/plans/1099-nec-pay.md "Removing the temporary Baker count".
            table.HasCheckConstraint(
                "ck_tournaments_paid_entry_count_nonnegative",
                "paid_entry_count IS NULL OR paid_entry_count >= 0"));

        builder.ConfigureShadowId();

        builder.Property(tournament => tournament.Id)
            .IsUlid();

        builder.HasAlternateKey(tournament => tournament.Id);

        builder.Property(tournament => tournament.Name)
            .HasMaxLength(127)
            .IsRequired();

        builder.Property(tournament => tournament.TournamentType)
            .IsRequired();

        builder.Property(tournament => tournament.StartDate)
            .IsRequired();

        builder.Property(tournament => tournament.EndDate)
            .IsRequired();

        builder.Property(tournament => tournament.StatsEligible)
            .IsRequired();

        builder.Property(tournament => tournament.Status)
            .IsRequired();

        builder.Property(tournament => tournament.TitleEligible)
            .IsRequired();

        builder.Property(tournament => tournament.BowlingCenterId)
            .HasMaxLength(6);

        builder.HasOne(tournament => tournament.BowlingCenter)
            .WithMany()
            .HasForeignKey(tournament => tournament.BowlingCenterId)
            .HasPrincipalKey(bowlingCenter => bowlingCenter.CertificationNumber)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(tournament => tournament.PatternLengthCategory);

        builder.Property(tournament => tournament.PatternRatioCategory);

        builder.Property(tournament => tournament.OilPatternRevealDateTime)
            .HasColumnName("oil_pattern_reveal_date_utc");

        builder.Property(tournament => tournament.OilPatternAnnouncedAtUtc)
            .HasColumnName("oil_pattern_announced_at_utc");

        builder.Property(tournament => tournament.LegacyId)
            .ValueGeneratedNever();

        builder.HasIndex(tournament => tournament.LegacyId)
            .IsUnique()
            .AreNullsDistinct();

        builder.Property(tournament => tournament.SeasonId)
            .IsUlid(SeasonConfiguration.ForeignKeyName);

        builder.HasOne(tournament => tournament.Season)
            .WithMany(season => season.Tournaments)
            .HasForeignKey(tournament => tournament.SeasonId)
            .HasPrincipalKey(season => season.Id)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(tournament => tournament.Sponsors)
            .WithOne(tournamentSponsor => tournamentSponsor.Tournament)
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(tournament => tournament.PreviousTournamentId)
            .HasColumnName("previous_tournament_id")
            .HasMaxLength(26)
            .IsFixedLength();

        builder.HasOne<Tournament>()
            .WithMany()
            .HasForeignKey(tournament => tournament.PreviousTournamentId)
            .HasPrincipalKey(tournament => tournament.Id)
            .OnDelete(DeleteBehavior.SetNull);

        // A tournament is the previous tournament of one other tournament only. Postgres treats NULLs as distinct
        // in a unique index, so any number of tournaments can have no previous tournament.
        builder.HasIndex(tournament => tournament.PreviousTournamentId)
            .IsUnique();

        builder.Property(tournament => tournament.EntryFee)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(tournament => tournament.NebaAddedMoney)
            .HasPrecision(9, 2)
            .IsRequired();

        builder.Property(tournament => tournament.ExternalRegistrationUrl)
            .HasColumnName("external_registration_url")
            .HasMaxLength(511);

        builder.HasStoredFile(tournament => tournament.Logo,
            containerColumnName: "logo_container",
            filePathColumnName: "logo_file_path",
            contentTypeColumnName: "logo_content_type",
            sizeInBytesColumnName: "logo_size_in_bytes");

        builder.HasMany(tournament => tournament.OilPatterns)
            .WithOne(tournamentOilPattern => tournamentOilPattern.Tournament)
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        // Set by every results sync; null until results are recorded. Backfilled by AddTaxReportingEarnings.
        builder.Property(tournament => tournament.ResultsRecordedAt)
            .HasColumnName("results_recorded_at_utc");

        // TEMPORARY: remove when registrations move to the website. The Baker's paid check-ins in the Software,
        // copied by SyncPaidEntryCountJob. Null until copied; always null for a non-Baker.
        builder.Property(tournament => tournament.PaidEntryCount)
            .HasColumnName("paid_entry_count");

        // TEMPORARY: remove when registrations move to the website.
        builder.Property(tournament => tournament.PaidEntryCountCopiedAtUtc)
            .HasColumnName("paid_entry_count_copied_at_utc");

        builder.HasMany(tournament => tournament.SkippedResults)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(tournament => tournament.SkippedResults)
            .HasField("_skippedResults")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}