using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TournamentLineageConfiguration
    : IEntityTypeConfiguration<TournamentLineage>
{
    public void Configure(EntityTypeBuilder<TournamentLineage> builder)
    {
        builder.ToTable("tournament_lineages", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_tournament_lineages_lineage_rate", "lineage_rate > 0");
            table.HasCheckConstraint("ck_tournament_lineages_trophy_donation", "trophy_donation >= 0");
            table.HasCheckConstraint("ck_tournament_lineages_typed_finals_games", "typed_finals_games >= 0");
        });

        builder.ConfigureShadowId();

        builder.Property(lineage => lineage.Id)
            .IsUlid();

        builder.HasAlternateKey(lineage => lineage.Id);

        builder.Property(lineage => lineage.TournamentId)
            .IsUlid("tournament_id")
            .IsRequired();

        builder.Property(lineage => lineage.LineageRate)
            .HasPrecision(4, 2);

        builder.Property(lineage => lineage.TrophyDonation)
            .HasPrecision(6, 2);

        builder.HasOne<Tournament>()
            .WithMany()
            .HasForeignKey(lineage => lineage.TournamentId)
            .HasPrincipalKey(tournament => tournament.Id)
            .OnDelete(DeleteBehavior.Cascade);

        // One lineage per tournament.
        builder.HasIndex(lineage => lineage.TournamentId)
            .IsUnique();

        builder.OwnsOne(lineage => lineage.Official, official =>
        {
            official.Property(f => f.Entries).HasColumnName("official_entries");
            official.Property(f => f.GamesPerSquad).HasColumnName("official_games_per_squad");
            official.Property(f => f.GamesNotFinished).HasColumnName("official_games_not_finished");
            official.Property(f => f.QualifyingGames).HasColumnName("official_qualifying_games");
            official.Property(f => f.FinalsGames).HasColumnName("official_finals_games");
            official.Property(f => f.TotalGames).HasColumnName("official_total_games");
            official.Property(f => f.Rate).HasColumnName("official_rate").HasPrecision(4, 2);
            official.Property(f => f.TrophyDonation).HasColumnName("official_trophy_donation").HasPrecision(6, 2);
            official.Property(f => f.IncludesProjection).HasColumnName("official_includes_projection");
            official.Property(f => f.MadeAtUtc).HasColumnName("official_made_at_utc");

            // IsUlid() takes no nullable ID, so map it as Registration.BowlerMembershipId is mapped.
            official.Property(f => f.ArtifactId)
                .HasColumnName("official_artifact_id")
                .HasMaxLength(26)
                .IsFixedLength();
        });
    }
}
