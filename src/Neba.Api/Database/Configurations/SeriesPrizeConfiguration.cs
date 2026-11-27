using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class SeriesPrizeConfiguration
    : IEntityTypeConfiguration<SeriesPrize>
{
    public void Configure(EntityTypeBuilder<SeriesPrize> builder)
    {
        builder.ToTable("series_prizes", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_series_prizes_position_positive", "position > 0");
            table.HasCheckConstraint("ck_series_prizes_amount_not_negative", "amount >= 0");
        });

        // series_id int -> series.id, cascade (set in SeriesConfiguration).
        builder.Property<int>(SeriesConfiguration.ForeignKeyName)
            .IsRequired();

        builder.Property(prize => prize.Position)
            .ValueGeneratedNever();

        // One amount per Series Position. Update in place; never delete and re-add a key in one save.
        builder.HasKey(SeriesConfiguration.ForeignKeyName, nameof(SeriesPrize.Position));

        builder.Property(prize => prize.Amount)
            .HasPrecision(7, 2)
            .IsRequired();
    }
}
