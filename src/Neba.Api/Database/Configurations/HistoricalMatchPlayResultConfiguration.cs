using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Database.Entities;

namespace Neba.Api.Database.Configurations;

internal sealed class HistoricalMatchPlayResultConfiguration : IEntityTypeConfiguration<HistoricalMatchPlayResult>
{
    public void Configure(EntityTypeBuilder<HistoricalMatchPlayResult> builder)
    {
        builder.ToTable("match_play_results", AppDbContext.HistoricalSchema);

        builder.HasKey(result => new { result.TournamentId, result.BowlerId, result.Round })
            .HasName("pk_historical_match_play_results");

        builder.Property(result => result.Won).IsRequired();
        builder.Property(result => result.Forfeited).IsRequired();

        builder.HasOne(result => result.Tournament)
            .WithMany()
            .HasForeignKey(result => result.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(result => result.Bowler)
            .WithMany()
            .HasForeignKey(result => result.BowlerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(result => result.BowlerId)
            .HasDatabaseName("ix_historical_match_play_results_bowler_id");
    }
}
