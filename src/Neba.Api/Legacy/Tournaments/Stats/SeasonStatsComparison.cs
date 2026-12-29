using System.Globalization;

using Microsoft.EntityFrameworkCore;
using Microsoft.FeatureManagement;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Stats.Domain;

namespace Neba.Api.Legacy.Tournaments.Stats;

// Works the season out with the live flags and with the flags asked for, and compares both with what is stored.
internal sealed class SeasonStatsComparison(
    AppDbContext db,
    SeasonStatsBuilder builder,
    IFeatureManager features,
    [FromKeyedServices("software")] IPlacementPlaySource softwarePlacement,
    WebsitePlacementPlaySource websitePlacement)
{
    public async Task<CompareSeasonStatsResponse?> CompareAsync(
        int seasonYear, IReadOnlyList<string> names, CancellationToken ct)
    {
        var season = await db.Seasons.AsNoTracking().SingleOrDefaultAsync(s => s.EndDate.Year == seasonYear, ct);
        if (season is null)
        {
            return null;
        }

        var live = await features.ReadStatsSourcesAsync();
        var candidate = names.Aggregate(live, (sources, name) => sources | Enum.Parse<StatsSources>(name));
        var before = await builder.BuildAsync(season, live, ct);
        var after = candidate == live ? before : await builder.BuildAsync(season, candidate, ct);

        var rows = await db.BowlerSeasonStats.AsNoTracking().Where(s => s.SeasonId == season.Id).ToListAsync(ct);
        var unmapped = before.UnmappedBowlers.Keys.Concat(after.UnmappedBowlers.Keys).ToHashSet();

        var stored = Differences(rows.Select(ToResult), before.Results, unmapped);
        var switched = Differences(before.Results, after.Results, unmapped);
        var (placement, placementProblems) = await ComparePlacementAsync(season.Id, ct);

        var placementCounts = candidate.HasFlag(StatsSources.PlacementPlay);
        List<string> stops = [.. after.Stops, .. placementCounts ? placementProblems : []];

        return new CompareSeasonStatsResponse(
            stored.Count == 0 && switched.Count == 0 && stops.Count == 0 && (!placementCounts || placement.Count == 0),
            rows.Count == 0 ? null : rows.Max(r => r.LastUpdatedUtc),
            live.ToString(),
            candidate.ToString(),
            stored.Concat(switched).GroupBy(d => d.Figure).ToDictionary(g => g.Key, g => g.Count()),
            stored,
            switched,
            stops,
            [.. placement, .. placementCounts ? [] : placementProblems],
            await CupAgainstPayoutsAsync(season.Id, after.Results, ct),
            after.SideCutRows,
            [.. before.UnmappedBowlers.Values.Order()]);
    }

    private async Task<(List<string> Differences, List<string> Problems)> ComparePlacementAsync(
        SeasonId seasonId, CancellationToken ct)
    {
        var allSeries = await db.Series.AsNoTracking()
            .Include(s => s.Stages)
            .Include(s => s.FieldEntries)
            .Where(s => s.SeasonId == seasonId)
            .AsSplitQuery()
            .ToListAsync(ct);
        List<string> differences = [];
        List<string> problems = [];

        foreach (var series in allSeries)
        {
            foreach (var tournamentId in series.Stages.Where(s => s.Kind == StageKind.Placement).Select(s => s.TournamentId))
            {
                List<BowlerId> field = [.. series.FieldEntries.Select(e => e.BowlerId)];
                var old = await softwarePlacement.ReadAsync(tournamentId, field, ct);
                var read = await websitePlacement.ReadAsync(tournamentId, field, ct);

                if (old.Problem is not null || read.Problem is not null)
                {
                    problems.AddRange(new[] { old.Problem, read.Problem }
                        .OfType<string>()
                        .Select(problem => $"{series.Name}: {problem}"));
                    continue;
                }

                // FlaggedPlacementPlaySource refuses the website's records when one of these is missing.
                if (!old.Blocks.Keys.All(read.Blocks.ContainsKey))
                {
                    problems.Add($"{series.Name}: the website lacks squad scores that the management software has.");
                }

                // The Software holds a forfeit as a score of 1; the website holds no score.
                var oldFinishes = old.MatchPlay.ToDictionary(
                    f => f.Key, f => f.Value.Score <= 1 ? f.Value with { Score = null } : f.Value);

                // Block values are not compared: the facts reader takes them from website squad scores with either source.
                differences.AddRange(oldFinishes.Keys.Union(read.MatchPlay.Keys)
                    .Where(id => !Equals(oldFinishes.GetValueOrDefault(id), read.MatchPlay.GetValueOrDefault(id)))
                    .Select(id => $"{series.Name}, bowler {id}: {oldFinishes.GetValueOrDefault(id)} "
                        + $"then {read.MatchPlay.GetValueOrDefault(id)}"));
            }
        }

        return (differences, problems);
    }

    // The same payout read GetSeasonStatsQueryHandler adds to winnings.
    private async Task<List<CupAgainstPayout>> CupAgainstPayoutsAsync(
        SeasonId seasonId, IReadOnlyCollection<SeasonStatsResult> results, CancellationToken ct)
    {
        var payouts = (await db.Series.AsNoTracking()
                .Where(series => series.SeasonId == seasonId)
                .SelectMany(series => series.Payouts, (_, payout) => new { payout.BowlerId, payout.Amount })
                .ToListAsync(ct))
            .GroupBy(p => p.BowlerId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        var cups = results.Where(r => r.CupEarnings != 0).ToDictionary(r => r.BowlerId, r => r.CupEarnings);

        return [.. cups.Keys.Union(payouts.Keys)
            .Select(id => new CupAgainstPayout(id, cups.GetValueOrDefault(id), payouts.GetValueOrDefault(id)))];
    }

    private static List<StatDifference> Differences(
        IEnumerable<SeasonStatsResult> before, IEnumerable<SeasonStatsResult> after, HashSet<BowlerId> unmapped)
    {
        var old = before.Where(r => !unmapped.Contains(r.BowlerId)).ToDictionary(r => r.BowlerId, Rounded);
        var now = after.Where(r => !unmapped.Contains(r.BowlerId)).ToDictionary(r => r.BowlerId, Rounded);
        var properties = typeof(SeasonStatsResult).GetProperties()
            .Where(p => p.Name is not (nameof(SeasonStatsResult.BowlerId) or nameof(SeasonStatsResult.LastUpdatedUtc)))
            .ToList();
        List<StatDifference> differences = [];

        foreach (var id in old.Keys.Union(now.Keys))
        {
            var hasOld = old.TryGetValue(id, out var a);
            var hasNow = now.TryGetValue(id, out var b);
            if (!hasOld || !hasNow)
            {
                differences.Add(new StatDifference(id, "Bowler", hasOld ? "row" : null, hasNow ? "row" : null));
                continue;
            }

            // Compare values, not text: 1.50 and 1.5 are equal.
            differences.AddRange(properties
                .Where(p => !Equals(p.GetValue(a), p.GetValue(b)))
                .Select(p => new StatDifference(id, p.Name,
                    Convert.ToString(p.GetValue(a), CultureInfo.InvariantCulture),
                    Convert.ToString(p.GetValue(b), CultureInfo.InvariantCulture))));
        }

        return differences;
    }

    // The columns hold 2 and 1 decimal places.
    private static SeasonStatsResult Rounded(SeasonStatsResult r) => r with
    {
        FieldAverage = Math.Round(r.FieldAverage, 2, MidpointRounding.AwayFromZero),
        AverageFinish = r.AverageFinish is { } finish ? Math.Round(finish, 1, MidpointRounding.AwayFromZero) : null,
    };

    private static SeasonStatsResult ToResult(BowlerSeasonStats s) => new(
        BowlerId: s.BowlerId,
        IsMember: s.IsMember,
        IsRookie: s.IsRookie,
        IsSenior: s.IsSenior,
        IsSuperSenior: s.IsSuperSenior,
        IsWoman: s.IsWoman,
        IsYouth: s.IsYouth,
        EligibleTournaments: s.EligibleTournaments,
        TotalTournaments: s.TotalTournaments,
        EligibleEntries: s.EligibleEntries,
        TotalEntries: s.TotalEntries,
        Cashes: s.Cashes,
        Finals: s.Finals,
        TotalGames: s.TotalGames,
        TotalPinfall: s.TotalPinfall,
        FieldAverage: s.FieldAverage,
        QualifyingHighGame: s.QualifyingHighGame,
        HighBlock: s.HighBlock,
        HighFinish: s.HighFinish,
        AverageFinish: s.AverageFinish,
        MatchPlayWins: s.MatchPlayWins,
        MatchPlayLosses: s.MatchPlayLosses,
        MatchPlayGames: s.MatchPlayGames,
        MatchPlayPinfall: s.MatchPlayPinfall,
        MatchPlayHighGame: s.MatchPlayHighGame,
        BowlerOfTheYearPoints: s.BowlerOfTheYearPoints,
        SeniorOfTheYearPoints: s.SeniorOfTheYearPoints,
        SuperSeniorOfTheYearPoints: s.SuperSeniorOfTheYearPoints,
        WomanOfTheYearPoints: s.WomanOfTheYearPoints,
        YouthOfTheYearPoints: s.YouthOfTheYearPoints,
        TournamentWinnings: s.TournamentWinnings,
        CupEarnings: s.CupEarnings,
        Credits: s.Credits,
        LastUpdatedUtc: s.LastUpdatedUtc);
}