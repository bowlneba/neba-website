using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class SeriesConfiguration
    : IEntityTypeConfiguration<Series>
{
    internal const string ForeignKeyName = "series_id";

    public void Configure(EntityTypeBuilder<Series> builder)
    {
        builder.ToTable("series", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint(
                "ck_series_points_list_status_timestamps",
                $"(points_list_status = {StageStatus.Pending.Value} AND points_list_computed_at_utc IS NULL AND points_list_official_at_utc IS NULL) OR " +
                $"(points_list_status = {StageStatus.Computed.Value} AND points_list_computed_at_utc IS NOT NULL AND points_list_official_at_utc IS NULL) OR " +
                $"(points_list_status = {StageStatus.Official.Value} AND points_list_computed_at_utc IS NOT NULL AND points_list_official_at_utc IS NOT NULL)");

            table.HasCheckConstraint(
                "ck_series_finale_all_or_none",
                "(finale_finalist_count IS NULL AND finale_date IS NULL AND finale_start_time IS NULL) OR " +
                "(finale_finalist_count IS NOT NULL AND finale_date IS NOT NULL AND finale_start_time IS NOT NULL)");

            table.HasCheckConstraint(
                "ck_series_finale_official_requires_finale",
                "finale_official_at_utc IS NULL OR finale_finalist_count IS NOT NULL");
        });

        builder.ConfigureShadowId();

        builder.Property(series => series.Id)
            .IsUlid();

        builder.HasAlternateKey(series => series.Id);

        builder.Property(series => series.Name)
            .HasMaxLength(Series.NameMaxLength)
            .IsRequired();

        builder.HasStoredFile(series => series.Logo,
            containerColumnName: "logo_container",
            filePathColumnName: "logo_file_path",
            contentTypeColumnName: "logo_content_type",
            sizeInBytesColumnName: "logo_size_in_bytes");

        // The Finale is owned by the Series and stored in its row. Its required columns make EF read it as
        // null when every finale_* column is null (a Series with no Finale).
        builder.OwnsOne(series => series.Finale, finale =>
        {
            finale.Property(f => f.FinalistCount).HasColumnName("finale_finalist_count").IsRequired();
            finale.Property(f => f.Date).HasColumnName("finale_date").IsRequired();
            finale.Property(f => f.StartTime).HasColumnName("finale_start_time").IsRequired();
            finale.Property(f => f.BowlingCenterId).HasColumnName("finale_bowling_center_id").HasMaxLength(6);

            finale.HasOne<BowlingCenter>()
                .WithMany()
                .HasForeignKey(f => f.BowlingCenterId)
                .HasPrincipalKey(bowlingCenter => bowlingCenter.CertificationNumber)
                .OnDelete(DeleteBehavior.NoAction);
        });

        builder.Property(series => series.SeasonId)
            .IsUlid(SeasonConfiguration.ForeignKeyName);

        builder.HasOne<Season>()
            .WithMany()
            .HasForeignKey(series => series.SeasonId)
            .HasPrincipalKey(season => season.Id)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(series => series.Stages)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(series => series.Stages)
            .HasField("_stages")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Date, null until the point list computes.
        builder.Property(series => series.BackfillAsOf);

        // Nullable typed ID, configured directly like SeriesFieldEntry.SourceStageId. Null means the last Qualifying tournament.
        builder.Property(series => series.PointsListTournamentId)
            .HasColumnName("points_list_tournament_id")
            .HasMaxLength(26)
            .IsFixedLength();

        builder.HasOne<Tournament>()
            .WithMany()
            .HasForeignKey(series => series.PointsListTournamentId)
            .HasPrincipalKey(tournament => tournament.Id)
            .OnDelete(DeleteBehavior.NoAction);

        // Status 0 is Pending and the CLR default, so existing rows fill themselves.
        builder.Property(series => series.PointsListStatus)
            .HasDefaultValue(StageStatus.Pending)
            .IsRequired();

        builder.Property(series => series.PointsListComputedAt)
            .HasColumnName("points_list_computed_at_utc");

        builder.Property(series => series.PointsListOfficialAt)
            .HasColumnName("points_list_official_at_utc");

        builder.Property(series => series.PointsListIsStale)
            .HasDefaultValue(false)
            .IsRequired();

        builder.HasMany(series => series.PointsListOverrides)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(series => series.PointsListOverrides)
            .HasField("_pointsListOverrides")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Optimistic concurrency token. An int, not xmin, because xmin does not change when only child rows change.
        // Every advancement mutator bumps it in the domain. The default fills the existing rows.
        builder.Property(series => series.Version)
            .HasDefaultValue(0)
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasMany(series => series.FieldEntries)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(series => series.FieldEntries)
            .HasField("_fieldEntries")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(series => series.Positions)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(series => series.Positions)
            .HasField("_positions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // On the Series, not the owned Finale, which ReplaceConfiguration replaces on every rename or reschedule.
        builder.Property(series => series.FinaleOfficialAt)
            .HasColumnName("finale_official_at_utc");

        builder.HasMany(series => series.PrizeFund)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(series => series.PrizeFund)
            .HasField("_prizeFund")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // ClientCascade: removing a payout from the collection deletes the row, and the database still refuses a
        // Series delete. Never load Payouts and then remove the Series.
        builder.HasMany(series => series.Payouts)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.ClientCascade);

        builder.Navigation(series => series.Payouts)
            .HasField("_payouts")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(series => series.IsLocked);
        builder.Ignore(series => series.HasFinale);
    }
}