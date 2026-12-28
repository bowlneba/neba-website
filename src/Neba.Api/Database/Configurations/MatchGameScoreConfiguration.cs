using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class MatchGameScoreConfiguration : IEntityTypeConfiguration<MatchGameScore>
{
    public void Configure(EntityTypeBuilder<MatchGameScore> builder)
    {
        builder.ToTable("match_game_scores", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_match_game_scores_game_number", "game_number >= 1");
            table.HasCheckConstraint("ck_match_game_scores_score", "score BETWEEN 0 AND 300");
        });

        builder.ConfigureShadowId();
        builder.Property<int>(MatchCompetitorConfiguration.ForeignKeyName).IsRequired();

        builder.Property(score => score.GameNumber).HasColumnName("game_number").IsRequired();

        // Nullable ID: mapped by hand, as Tournament.PreviousTournamentId is. Null for a Baker game.
        builder.Property(score => score.BowlerId)
            .HasColumnName(BowlerConfiguration.ForeignKeyName)
            .HasMaxLength(26)
            .IsFixedLength();

        builder.HasOne<Bowler>()
            .WithMany()
            .HasForeignKey(score => score.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(score => score.Score).HasColumnName("score").IsRequired();

        builder.HasIndex(MatchCompetitorConfiguration.ForeignKeyName, nameof(MatchGameScore.GameNumber)).IsUnique();
        builder.HasIndex(score => score.BowlerId);
    }
}
