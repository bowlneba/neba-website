using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class RegistrationConfiguration : IEntityTypeConfiguration<Registration>
{
    public void Configure(EntityTypeBuilder<Registration> builder)
    {
        builder.ToTable("registrations", AppDbContext.DefaultSchema);

        builder.ConfigureShadowId();

        builder.Property(registration => registration.Id)
            .IsUlid();

        builder.HasAlternateKey(registration => registration.Id);

        builder.Property(registration => registration.SquadId)
            .IsUlid(SquadConfiguration.ForeignKeyName)
            .IsRequired();

        builder.HasOne(registration => registration.Squad)
            .WithMany()
            .HasForeignKey(registration => registration.SquadId)
            .HasPrincipalKey(squad => squad.Id)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(registration => registration.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName)
            .IsRequired();

        builder.HasOne(registration => registration.Bowler)
            .WithMany()
            .HasForeignKey(registration => registration.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Cascade);

        // One registration per bowler per squad.
        builder.HasIndex(registration => new { registration.SquadId, registration.BowlerId })
            .IsUnique();

        builder.Property(registration => registration.Status)
            .HasColumnName("status")
            .IsRequired();

        // Not unique per squad: two bowlers can hold one spot for a moment while staff swap them.
        builder.ComplexProperty(registration => registration.LaneAssignment, lane =>
        {
            lane.Property(assignment => assignment.LaneNumber)
                .HasColumnName("lane_number");

            lane.Property(assignment => assignment.SpotLetter)
                .HasColumnName("spot_letter")
                .HasMaxLength(LaneAssignment.MaxSpotLetterLength);
        });

        // Nullable ID: mapped by hand, as Tournament.PreviousTournamentId is.
        builder.Property(registration => registration.BowlerMembershipId)
            .HasColumnName("bowler_membership_id")
            .HasMaxLength(26)
            .IsFixedLength();

        // SetNull, so either record can be deleted first.
        builder.HasOne<BowlerMembership>()
            .WithMany()
            .HasForeignKey(registration => registration.BowlerMembershipId)
            .HasPrincipalKey(membership => membership.Id)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(registration => registration.LegacyId)
            .ValueGeneratedNever();

        builder.HasIndex(registration => registration.LegacyId)
            .IsUnique()
            .AreNullsDistinct();
    }
}
