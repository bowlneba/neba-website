using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TournamentPrizeListConfiguration
    : IEntityTypeConfiguration<TournamentPrizeList>
{
    internal const string ForeignKeyName = "tournament_prize_list_id";

    public void Configure(EntityTypeBuilder<TournamentPrizeList> builder)
    {
        // Financial: holds 1099 amounts.
        builder.ToTable("tournament_prize_lists", AppDbContext.FinancialSchema);

        builder.ConfigureShadowId();

        builder.Property(list => list.Id)
            .IsUlid();

        builder.HasAlternateKey(list => list.Id);

        builder.Property(list => list.TournamentId)
            .IsUlid("tournament_id")
            .IsRequired();

        builder.Property(list => list.HighSideCutTotal)
            .HasPrecision(6, 2);

        builder.ToTable(table => table.HasCheckConstraint(
            "ck_tournament_prize_lists_high_side_cut_total", "high_side_cut_total > 0"));

        builder.Property(list => list.SavedAtUtc)
            .IsRequired();

        builder.HasOne<Tournament>()
            .WithMany()
            .HasForeignKey(list => list.TournamentId)
            .HasPrincipalKey(tournament => tournament.Id)
            .OnDelete(DeleteBehavior.Cascade);

        // One list per tournament.
        builder.HasIndex(list => list.TournamentId)
            .IsUnique();

        builder.HasMany(list => list.SidePrizes)
            .WithOne()
            .HasForeignKey(ForeignKeyName)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(list => list.SidePrizes)
            .HasField("_sidePrizes")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
