using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    internal const string ForeignKeyName = "match_id";

    public void Configure(EntityTypeBuilder<Match> builder)
    {
        builder.ToTable("matches", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_matches_round", "round >= 1");
            table.HasCheckConstraint("ck_matches_match_number", "match_number >= 1");
            table.HasCheckConstraint("ck_matches_advancing_count", "advancing_count >= 1");
        });

        builder.ConfigureShadowId();
        builder.Property(match => match.Id).IsUlid();
        builder.HasAlternateKey(match => match.Id);

        builder.Property<int>(TournamentConfiguration.ForeignKeyName).IsRequired();

        builder.Property(match => match.BracketSide).HasColumnName("bracket_side");
        builder.Property(match => match.Round).HasColumnName("round").IsRequired();
        builder.Property(match => match.MatchNumber).HasColumnName("match_number").IsRequired();
        builder.Property(match => match.AdvancingCount).HasColumnName("advancing_count").IsRequired();

        // Single elimination has no side, so two nulls must collide.
        builder.HasIndex(
                TournamentConfiguration.ForeignKeyName,
                nameof(Match.BracketSide), nameof(Match.Round), nameof(Match.MatchNumber))
            .IsUnique()
            .AreNullsDistinct(false);

        builder.HasMany(match => match.Competitors)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(match => match.Competitors)
            .HasField("_competitors")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
