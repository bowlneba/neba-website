using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TournamentArtifactConfiguration : IEntityTypeConfiguration<TournamentArtifact>
{
    public void Configure(EntityTypeBuilder<TournamentArtifact> builder)
    {
        // The numbers are ArtifactCategory and ArtifactAudience values.
        builder.ToTable("tournament_artifacts", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_tournament_artifacts_category_known", "category IN (1, 2, 3)");
            table.HasCheckConstraint("ck_tournament_artifacts_audience_known", "audience IN (1, 2)");
            // Only the reports a public copy is kept of.
            table.HasCheckConstraint("ck_tournament_artifacts_report_saved", "report IN (1, 2)");
            table.HasCheckConstraint("ck_tournament_artifacts_prize_list_copy_known", "prize_list_copy IN (1, 2)");
            table.HasCheckConstraint(
                "ck_tournament_artifacts_one_generated_kind", "report IS NULL OR prize_list_copy IS NULL");
            // The USBC copy carries USBC IDs.
            table.HasCheckConstraint(
                "ck_tournament_artifacts_usbc_copy_staff_only", "prize_list_copy IS DISTINCT FROM 2 OR audience = 2");
        });

        builder.ConfigureShadowId();
        builder.Property(artifact => artifact.Id).IsUlid();
        builder.HasAlternateKey(artifact => artifact.Id);

        builder.Property(artifact => artifact.TournamentId).IsUlid("tournament_id").IsRequired();
        builder.Property(artifact => artifact.SquadId).HasColumnName("squad_id").HasMaxLength(26).IsFixedLength();
        builder.Property(artifact => artifact.Name).HasMaxLength(TournamentArtifactLimits.MaxNameLength).IsRequired();
        builder.Property(artifact => artifact.Category).HasColumnName("category").IsRequired();
        builder.Property(artifact => artifact.Audience).HasColumnName("audience").IsRequired();
        builder.HasStoredFile(artifact => artifact.File);
        builder.Property(artifact => artifact.AddedBy).HasMaxLength(256).IsRequired();
        builder.Property(artifact => artifact.AddedAtUtc).IsRequired();

        builder.Property(artifact => artifact.Report).HasColumnName("report");
        builder.Property(artifact => artifact.OutdatedAtUtc).HasColumnName("outdated_at_utc");
        builder.Property(artifact => artifact.PrizeListCopy).HasColumnName("prize_list_copy");
        builder.Property(artifact => artifact.SourceFingerprint)
            .HasColumnName("source_fingerprint")
            .HasMaxLength(64)
            .IsFixedLength();

        // The filtered index below leaves out the files staff add, so listing a tournament's files keeps its own.
        builder.HasIndex(artifact => artifact.TournamentId);

        // One copy of each report; any number of files staff add.
        builder.HasIndex(artifact => new { artifact.TournamentId, artifact.Report })
            .IsUnique()
            .HasFilter("report IS NOT NULL");

        // One of each prize list copy.
        builder.HasIndex(artifact => new { artifact.TournamentId, artifact.PrizeListCopy })
            .IsUnique()
            .HasFilter("prize_list_copy IS NOT NULL");

        // NoAction: deleting a tournament removes its artifacts in the handler, which also removes their files.
        builder.HasOne<Tournament>().WithMany()
            .HasForeignKey(artifact => artifact.TournamentId).HasPrincipalKey(tournament => tournament.Id)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Squad>().WithMany()
            .HasForeignKey(artifact => artifact.SquadId).HasPrincipalKey(squad => squad.Id)
            .OnDelete(DeleteBehavior.SetNull);
    }
}