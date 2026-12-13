using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Database.Configurations;

/// <summary>
/// One row per bowler with an SSN on file. No navigation from <see cref="Bowler"/>, so loading it is a deliberate act.
/// </summary>
internal sealed class BowlerSsnConfiguration
    : IEntityTypeConfiguration<BowlerSsn>
{
    public void Configure(EntityTypeBuilder<BowlerSsn> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Both columns are NOT NULL; this also stops an empty or cut-short value.
        builder.ToTable("bowler_ssns", AppDbContext.FinancialSchema, table =>
            table.HasCheckConstraint(
                "ck_bowler_ssns_ssn_present",
                $"ssn_encrypted <> '' AND char_length(ssn_hash) = {EncryptedValueConfiguration.HashLength}"));

        // Keyed by the bowler, with no shadow id (as BowlerSeasonStatsConfiguration).
        builder.HasKey(bowlerSsn => bowlerSsn.BowlerId);

        builder.Property(bowlerSsn => bowlerSsn.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName);

        // No navigation at either end, so no bowler query can join this table by accident.
        // The row goes with its bowler.
        builder.HasOne<Bowler>()
            .WithOne()
            .HasForeignKey<BowlerSsn>(bowlerSsn => bowlerSsn.BowlerId)
            .HasPrincipalKey<Bowler>(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasEncryptedValue(bowlerSsn => bowlerSsn.Ssn, "ssn")
            .HasUniqueHash();

        // A row exists only when an SSN is on file. Without this, EF maps an owned type that shares
        // the table to nullable columns.
        builder.Navigation(bowlerSsn => bowlerSsn.Ssn)
            .IsRequired();

    }
}