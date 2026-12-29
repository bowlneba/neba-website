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

        // NoAction: deleting a tournament removes its artifacts in the handler, which also removes their files.
        builder.HasOne<Tournament>().WithMany()
            .HasForeignKey(artifact => artifact.TournamentId).HasPrincipalKey(tournament => tournament.Id)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Squad>().WithMany()
            .HasForeignKey(artifact => artifact.SquadId).HasPrincipalKey(squad => squad.Id)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
