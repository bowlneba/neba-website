using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class TournamentSideCutConfiguration
    : IEntityTypeConfiguration<TournamentSideCut>
{
    public void Configure(EntityTypeBuilder<TournamentSideCut> builder)
    {
        builder.ToTable("tournament_side_cuts", AppDbContext.DefaultSchema);

        builder.Property<int>(TournamentConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(sideCut => sideCut.SideCutId)
            .IsUlid(SideCutConfiguration.ForeignKey)
            .IsRequired();

        builder.Property(sideCut => sideCut.Priority)
            .IsRequired();

        builder.Property(sideCut => sideCut.Ratio)
            .IsRequired();

        builder.HasKey(TournamentConfiguration.ForeignKeyName, nameof(TournamentSideCut.SideCutId));

        builder.HasOne(sideCut => sideCut.SideCut)
            .WithMany()
            .HasForeignKey(sideCut => sideCut.SideCutId)
            .HasPrincipalKey(sideCut => sideCut.Id)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
