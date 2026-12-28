using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TournamentFinalistConfiguration : IEntityTypeConfiguration<TournamentFinalist>
{
    public void Configure(EntityTypeBuilder<TournamentFinalist> builder)
    {
        builder.ToTable("tournament_finalists", AppDbContext.DefaultSchema, table =>
            table.HasCheckConstraint("ck_tournament_finalists_seed", "seed IS NULL OR seed >= 1"));

        builder.ConfigureShadowId();
        builder.Property(finalist => finalist.Id).IsUlid();
        builder.HasAlternateKey(finalist => finalist.Id);

        builder.Property<int>(TournamentConfiguration.ForeignKeyName).IsRequired();

        builder.Property(finalist => finalist.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName)
            .IsRequired();

        builder.HasOne(finalist => finalist.Bowler)
            .WithMany()
            .HasForeignKey(finalist => finalist.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(finalist => finalist.Seed)
            .HasColumnName("seed")
            .HasConversion<short>();

        builder.HasIndex(TournamentConfiguration.ForeignKeyName, nameof(TournamentFinalist.BowlerId)).IsUnique();
        builder.HasIndex(TournamentConfiguration.ForeignKeyName, nameof(TournamentFinalist.Seed)).IsUnique();
        builder.HasIndex(finalist => finalist.BowlerId);
    }
}
