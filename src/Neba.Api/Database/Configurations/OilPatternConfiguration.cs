using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class OilPatternConfiguration
    : IEntityTypeConfiguration<OilPattern>
{
    internal const string ForeignKeyName = "oil_pattern_id";

    public void Configure(EntityTypeBuilder<OilPattern> builder)
    {
        builder.ToTable("oil_patterns", AppDbContext.DefaultSchema);

        builder.ConfigureShadowId();

        builder.Property(pattern => pattern.Id)
            .IsUlid();

        builder.HasAlternateKey(pattern => pattern.Id);

        // Optimistic concurrency token: PostgreSQL's xmin. Assigning the pattern to a tournament does not change it.
        builder.Property(pattern => pattern.Version)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        builder.Property(pattern => pattern.Name)
            .HasMaxLength(63)
            .IsRequired();

        builder.Property(pattern => pattern.Length)
            .IsRequired();

        builder.Property(pattern => pattern.Volume)
            .HasPrecision(5, 3)
            .IsRequired();

        builder.Property(pattern => pattern.LeftRatio)
            .HasPrecision(4, 2)
            .IsRequired();

        builder.Property(pattern => pattern.RightRatio)
            .HasPrecision(4, 2)
            .IsRequired();

        builder.Property(pattern => pattern.KegelId)
            .ValueGeneratedNever();

        builder.HasIndex(pattern => pattern.KegelId)
            .IsUnique()
            .AreNullsDistinct();

        // A pattern a tournament uses cannot be deleted. NoAction, not Restrict: PostgreSQL 18 reports a Restrict
        // violation with another error code, which would not surface as ReferenceConstraintException.
        builder.HasMany(oilPattern => oilPattern.Tournaments)
            .WithOne(tournamentOilPattern => tournamentOilPattern.OilPattern)
            .HasPrincipalKey(pattern => pattern.Id)
            .HasForeignKey(tournamentOilPattern => tournamentOilPattern.OilPatternId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}