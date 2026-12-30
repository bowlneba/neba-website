using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class MatchCompetitorConfiguration : IEntityTypeConfiguration<MatchCompetitor>
{
    internal const string ForeignKeyName = "match_competitor_id";
    private const string FinalistForeignKey = "finalist_id";

    public void Configure(EntityTypeBuilder<MatchCompetitor> builder)
    {
        builder.ToTable("match_competitors", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_match_competitors_reason_needs_forfeit", "forfeit_reason IS NULL OR forfeited");
            table.HasCheckConstraint("ck_match_competitors_not_won_and_forfeited", "NOT (won AND forfeited)");
            table.HasCheckConstraint("ck_match_competitors_tie_breaker_score", "tie_breaker_score IS NULL OR tie_breaker_score >= 0");
        });

        builder.ConfigureShadowId();
        builder.Property<int>(MatchConfiguration.ForeignKeyName).IsRequired();

        builder.Property(competitor => competitor.TournamentFinalistId)
            .IsUlid(FinalistForeignKey)
            .IsRequired();

        // NoAction, not Restrict: a tournament delete cascades to finalists and matches in one statement.
        builder.HasOne<TournamentFinalist>()
            .WithMany()
            .HasForeignKey(competitor => competitor.TournamentFinalistId)
            .HasPrincipalKey(finalist => finalist.Id)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(competitor => competitor.Won).HasColumnName("won").IsRequired();

        // False is the CLR default too, so the database default is safe.
        builder.Property(competitor => competitor.Forfeited)
            .HasColumnName("forfeited").HasDefaultValue(false).IsRequired();

        builder.Property(competitor => competitor.ForfeitReason)
            .HasColumnName("forfeit_reason").HasMaxLength(MatchCompetitor.ForfeitReasonMaxLength);

        builder.Property(competitor => competitor.TieBreakerScore).HasColumnName("tie_breaker_score");

        builder.HasIndex(MatchConfiguration.ForeignKeyName, nameof(MatchCompetitor.TournamentFinalistId)).IsUnique();
        builder.HasIndex(competitor => competitor.TournamentFinalistId);

        builder.HasMany(competitor => competitor.Scores)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(competitor => competitor.Scores)
            .HasField("_scores")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}