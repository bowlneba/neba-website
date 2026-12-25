using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Contracts.Fines;
using Neba.Api.Features.Fines.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class BowlerFineConfiguration : IEntityTypeConfiguration<BowlerFine>
{
    public void Configure(EntityTypeBuilder<BowlerFine> builder)
    {
        // The numbers are FineStatus values: 1 is Paid, 2 is Waived.
        builder.ToTable("bowler_fines", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_bowler_fines_amount_positive", "amount > 0");
            table.HasCheckConstraint("ck_bowler_fines_status_known", "status IN (0, 1, 2)");
            table.HasCheckConstraint("ck_bowler_fines_paid_on_when_paid", "(status = 1) = (paid_on IS NOT NULL)");
            table.HasCheckConstraint("ck_bowler_fines_reason_when_waived", "(status = 2) = (waive_reason IS NOT NULL)");
            table.HasCheckConstraint("ck_bowler_fines_paid_place_when_paid", "paid_tournament_id IS NULL OR paid_on IS NOT NULL");
            table.HasCheckConstraint("ck_bowler_fines_paid_squad_has_tournament", "paid_squad_id IS NULL OR paid_tournament_id IS NOT NULL");
        });

        builder.ConfigureShadowId();
        builder.Property(fine => fine.Id).IsUlid();
        builder.HasAlternateKey(fine => fine.Id);

        builder.Property(fine => fine.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName).IsRequired();
        builder.Property(fine => fine.FineTemplateId).IsUlid(FineTemplateConfiguration.ForeignKeyName).IsRequired();
        builder.Property(fine => fine.Name).HasMaxLength(FineLimits.MaxNameLength).IsRequired();
        builder.Property(fine => fine.Amount).HasPrecision(6, 2).IsRequired();
        builder.Property(fine => fine.Note).HasMaxLength(FineLimits.MaxNoteLength);
        builder.Property(fine => fine.Status).HasColumnName("status").IsRequired();
        builder.Property(fine => fine.WaiveReason).HasMaxLength(FineLimits.MaxNoteLength);

        builder.Property(fine => fine.GivenTournamentId).IsUlid("given_tournament_id").IsRequired();

        // Nullable IDs: mapped by hand, as Registration.BowlerMembershipId is.
        builder.Property(fine => fine.GivenSquadId).HasColumnName("given_squad_id").HasMaxLength(26).IsFixedLength();
        builder.Property(fine => fine.PaidTournamentId).HasColumnName("paid_tournament_id").HasMaxLength(26).IsFixedLength();
        builder.Property(fine => fine.PaidSquadId).HasColumnName("paid_squad_id").HasMaxLength(26).IsFixedLength();

        builder.Property(fine => fine.Version).HasColumnName("xmin").HasColumnType("xid").IsRowVersion();

        // NoAction everywhere: nothing that has a fine is deleted from under it. Not Restrict, which PostgreSQL 18
        // reports with an error code that does not surface as ReferenceConstraintException (see OilPatternConfiguration).
        builder.HasOne(fine => fine.Bowler).WithMany()
            .HasForeignKey(fine => fine.BowlerId).HasPrincipalKey(bowler => bowler.Id).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<FineTemplate>().WithMany()
            .HasForeignKey(fine => fine.FineTemplateId).HasPrincipalKey(template => template.Id).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(fine => fine.GivenTournament).WithMany()
            .HasForeignKey(fine => fine.GivenTournamentId).HasPrincipalKey(tournament => tournament.Id).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(fine => fine.GivenSquad).WithMany()
            .HasForeignKey(fine => fine.GivenSquadId).HasPrincipalKey(squad => squad.Id).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(fine => fine.PaidTournament).WithMany()
            .HasForeignKey(fine => fine.PaidTournamentId).HasPrincipalKey(tournament => tournament.Id).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(fine => fine.PaidSquad).WithMany()
            .HasForeignKey(fine => fine.PaidSquadId).HasPrincipalKey(squad => squad.Id).OnDelete(DeleteBehavior.NoAction);

        // EF indexes each foreign key itself. #318 reads by paid tournament.
        builder.HasIndex(fine => fine.Status);
    }
}