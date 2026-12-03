using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class BowlerConfiguration
    : IEntityTypeConfiguration<Bowler>
{
    internal const string ForeignKeyName = "bowler_id";

    public void Configure(EntityTypeBuilder<Bowler> builder)
    {
        builder.ToTable("bowlers", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint(
                "ck_bowlers_software_address_status_time",
                "(software_address_status IS NULL) = (software_address_status_at_utc IS NULL)");
        });

        builder.ConfigureShadowId();

        builder.Property(bowler => bowler.Id)
            .IsUlid();

        builder.HasAlternateKey(bowler => bowler.Id);

        builder.OwnsOne(bowler => bowler.Name, nameBuilder =>
        {
            nameBuilder.HasIndex(name => new { name.LastName, name.FirstName });

            nameBuilder.Property(name => name.FirstName)
                .HasColumnName("first_name")
                .HasMaxLength(31)
                .IsRequired();

            nameBuilder.Property(name => name.MiddleName)
                .HasColumnName("middle_name")
                .HasMaxLength(31);

            nameBuilder.Property(name => name.LastName)
                .HasColumnName("last_name")
                .HasMaxLength(63)
                .IsRequired();

            nameBuilder.Property(name => name.Suffix)
                .HasColumnName("suffix")
                .HasMaxLength(7);

            nameBuilder.Property(name => name.Nickname)
                .HasColumnName("nickname")
                .HasMaxLength(31);
        });

        builder.Property(bowler => bowler.WebsiteId)
            .ValueGeneratedNever();

        builder.HasIndex(bowler => bowler.WebsiteId)
            .IsUnique()
            .AreNullsDistinct();

        builder.Property(bowler => bowler.LegacyId)
            .ValueGeneratedNever();

        builder.HasIndex(bowler => bowler.LegacyId)
            .IsUnique()
            .AreNullsDistinct();

        builder.Property(bowler => bowler.Gender)
            .IsRequired(false);

        builder.Property(bowler => bowler.DateOfBirth)
            .IsRequired(false);

        builder.Property(bowler => bowler.UsbcId)
            .HasMaxLength(20)
            .IsRequired(false);

        // Unique when present; null and blank IDs may repeat.
        builder.HasIndex(bowler => bowler.UsbcId)
            .IsUnique()
            .HasFilter("usbc_id IS NOT NULL AND usbc_id <> ''");

        // Optional: every address column is nullable. Coordinates stay optional too (an address with coordinates is verified).
        // Keeps the default column names; region and postal_code are not renamed to state, since a bowler's address can be Canadian.
        builder.HasAddress(bowler => bowler.Address);

        builder.HasEmailAddress(bowler => bowler.EmailAddress);

        // False is the CLR default, so HasDefaultValue(false) is safe and fills existing rows. Private setter; EF maps it by convention.
        builder.Property(bowler => bowler.IsDeceased)
            .HasDefaultValue(false)
            .IsRequired();

        // Normalized Software address text. Never displayed or returned; dropped with /legacy at Software sunset.
        builder.Property(bowler => bowler.LegacyAddressText)
            .HasMaxLength(150)
            .IsRequired(false);

        // False is the CLR default, so existing rows fill themselves.
        builder.Property(bowler => bowler.AddressCannotBeVerified)
            .HasDefaultValue(false)
            .IsRequired();

        // Null means nothing is outstanding.
        builder.Property(bowler => bowler.SoftwareAddressStatus)
            .IsRequired(false);

        builder.Property(bowler => bowler.SoftwareAddressStatusAt)
            .HasColumnName("software_address_status_at_utc")
            .IsRequired(false);

        // The normalized Software text a write-back replaced; empty when it was blank. Never displayed or returned.
        builder.Property(bowler => bowler.SoftwarePreviousAddressText)
            .HasMaxLength(150)
            .IsRequired(false);

        // Optimistic concurrency token: PostgreSQL's xmin. Not an int like Series.Version, because the sync writes
        // every bowler column and every writer (jobs, hand SQL, LINQPad) must move the token. xmin does not change
        // when only child rows change; nothing edited under this token lives in a child row.
        builder.Property(bowler => bowler.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();
    }
}