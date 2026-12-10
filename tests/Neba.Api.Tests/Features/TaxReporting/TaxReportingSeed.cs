using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Series;
using Neba.TestFactory.Tournaments;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Tests.Features.TaxReporting;

/// <summary>Seeds Series with a Placement Round, an optional Finale and saved payouts, for the tax reporting reader tests.</summary>
internal static class TaxReportingSeed
{
    /// <summary>A season wide enough to hold every date these tests use.</summary>
    internal static Season WideSeason()
        => SeasonFactory.Create(startDate: new DateOnly(2025, 1, 1), endDate: new DateOnly(2028, 12, 31));

    internal sealed record SeededSeries(SeriesAggregate Series, Tournament Placement);

    internal static async Task<SeededSeries> SeedSeriesAsync(
        AppDbContextFixture fixture,
        Season season,
        string name,
        DateOnly placementEnd,
        DateOnly? finaleDate,
        int finalistCount,
        bool cancelPlacement,
        IReadOnlyCollection<(int Position, BowlerId BowlerId, decimal Amount)> payouts,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(season);
        ArgumentNullException.ThrowIfNull(payouts);

        var placement = TournamentFactory.Create(
            name: $"{name} Placement",
            startDate: placementEnd,
            endDate: placementEnd,
            seasonId: season.Id);

        var series = SeriesFactory.CreateFor(
            season,
            [(placement, StageKind.Placement, null, null, null)],
            finale: finaleDate is { } date
                ? SeriesFinaleDefinitionFactory.Create(finalistCount: finalistCount, date: date)
                : null,
            name: name);

        await using var db = fixture.CreateDbContext();
        db.Tournaments.Add(placement);
        db.Series.Add(series);
        await db.SaveChangesAsync(ct);

        if (cancelPlacement)
        {
            await db.Database.ExecuteSqlRawAsync(
                "UPDATE app.tournaments SET status = 3 WHERE domain_id = {0}", [placement.Id.ToString()], ct);
        }

        foreach (var (position, bowlerId, amount) in payouts)
        {
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO app.series_payouts (series_id, position, bowler_id, amount) SELECT s.id, {0}, {1}, {2} FROM app.series s WHERE s.domain_id = {3}",
                [position, bowlerId.ToString(), amount, series.Id.ToString()],
                ct);
        }

        return new SeededSeries(series, placement);
    }
}
