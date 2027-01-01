using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Database.Entities;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Stats.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Stats.GetSeasonStats;

internal sealed class GetSeasonStatsQueryHandler(
    AppDbContext appDbContext,
    ISeasonStatsCalculator seasonStatsCalculator,
    IBowlerOfTheYearRaceCalculator bowlerOfTheYearRaceCalculator,
    IFusionCache cache)
        : IQueryHandler<GetSeasonStatsQuery, ErrorOr<SeasonStatsDto>>
{
    private readonly IQueryable<Tournament> _tournaments
        = appDbContext.Tournaments.AsNoTracking();
    private readonly IQueryable<BowlerSeasonStats> _bowlerSeasonStats
        = appDbContext.BowlerSeasonStats.AsNoTracking();
    private readonly IQueryable<HistoricalTournamentResult> _historicalTournamentResults
        = appDbContext.HistoricalTournamentResults.AsNoTracking();

    private readonly ISeasonStatsCalculator _seasonStatsCalculator = seasonStatsCalculator;
    private readonly IBowlerOfTheYearRaceCalculator _bowlerOfTheYearRaceCalculator = bowlerOfTheYearRaceCalculator;
    private readonly IFusionCache _cache = cache;

    public async Task<ErrorOr<SeasonStatsDto>> HandleAsync(GetSeasonStatsQuery query, CancellationToken cancellationToken)
    {
        var seasonsWithStats = await _bowlerSeasonStats
            .Select(stat => stat.SeasonId)
            .Distinct()
            .Join(appDbContext.Seasons.AsNoTracking(),
                seasonId => seasonId,
                season => season.Id,
                (_, season) => new SeasonWithStatsDto
                {
                    Id = season.Id,
                    Description = season.Description,
                    StartDate = season.StartDate,
                    EndDate = season.EndDate
                })
            .ToListAsync(cancellationToken);

        var season = query.SeasonYear.HasValue
            ? seasonsWithStats.FirstOrDefault(s => s.EndDate.Year == query.SeasonYear.Value || s.StartDate.Year == query.SeasonYear.Value)
            : seasonsWithStats.MaxBy(s => s.EndDate);

        if (season is null)
        {
            return StatsErrors.SeasonHasNoStats;
        }

        var descriptor = CacheDescriptors.Stats.BowlerSeasonStats(season.Id);

        return await _cache.GetOrSetAsync<SeasonStatsDto>(
             descriptor.Key,
             async (_, cancel) => await ComputeSeasonStatsAsync(season.Id, seasonsWithStats, cancel),
             tags: descriptor.Tags,
             token: cancellationToken);
    }

    private async Task<SeasonStatsDto> ComputeSeasonStatsAsync(
        SeasonId seasonId,
        List<SeasonWithStatsDto> seasonsWithStats,
        CancellationToken cancellationToken)
    {
        var season = seasonsWithStats.First(s => s.Id == seasonId);

        var tournamentCount = await _tournaments.CountAsync(
            tournament => tournament.SeasonId == seasonId
                && (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
                && tournament.StatsEligible,
            cancellationToken);

        var (numberOfGames, numberOfTournaments, numberOfEntries) = _seasonStatsCalculator.CalculateStatMinimums(tournamentCount);

        var storedStats = await _bowlerSeasonStats
            .Where(stat => stat.SeasonId == seasonId)
            .Select(stat => new BowlerSeasonStatsDto
            {
                BowlerId = stat.BowlerId,
                BowlerName = stat.Bowler.Name,
                IsMember = stat.IsMember,
                IsRookie = stat.IsRookie,
                IsSenior = stat.IsSenior,
                IsSuperSenior = stat.IsSuperSenior,
                IsWoman = stat.IsWoman,
                IsYouth = stat.IsYouth,
                EligibleTournaments = stat.EligibleTournaments,
                TotalTournaments = stat.TotalTournaments,
                EligibleEntries = stat.EligibleEntries,
                TotalEntries = stat.TotalEntries,
                Cashes = stat.Cashes,
                Finals = stat.Finals,
                QualifyingHighGame = stat.QualifyingHighGame,
                HighBlock = stat.HighBlock,
                MatchPlayWins = stat.MatchPlayWins,
                MatchPlayLosses = stat.MatchPlayLosses,
                MatchPlayGames = stat.MatchPlayGames,
                MatchPlayPinfall = stat.MatchPlayPinfall,
                MatchPlayHighGame = stat.MatchPlayHighGame,
                TotalGames = stat.TotalGames,
                TotalPinfall = stat.TotalPinfall,
                FieldAverage = stat.FieldAverage,
                HighFinish = stat.HighFinish,
                AverageFinish = stat.AverageFinish,
                BowlerOfTheYearPoints = stat.BowlerOfTheYearPoints,
                SeniorOfTheYearPoints = stat.SeniorOfTheYearPoints,
                SuperSeniorOfTheYearPoints = stat.SuperSeniorOfTheYearPoints,
                WomanOfTheYearPoints = stat.WomanOfTheYearPoints,
                YouthOfTheYearPoints = stat.YouthOfTheYearPoints,
                TournamentWinnings = stat.TournamentWinnings,
                CupEarnings = stat.CupEarnings,
                Credits = stat.Credits,
                LastUpdatedUtc = stat.LastUpdatedUtc
            }).ToListAsync(cancellationToken);

        // Series payouts are added when read; bowler_season_stats does not hold them.
        var seriesWinnings = await ReadSeriesWinningsAsync(seasonId, cancellationToken);

        var bowlerStats = storedStats.ConvertAll(stat => stat with
        {
            TournamentWinnings = stat.TournamentWinnings + seriesWinnings.GetValueOrDefault(stat.BowlerId)
        });

        var historicalProgressionResults = _historicalTournamentResults
            .Where(result => result.Tournament.SeasonId == seasonId)
            .Select(result => new BoyProgressionResultDto
            {
                BowlerId = result.Bowler.Id,
                BowlerName = result.Bowler.Name,
                BowlerDateOfBirth = result.Bowler.DateOfBirth,
                BowlerGender = result.Bowler.Gender == null
                    ? null
                    : result.Bowler.Gender.Value,
                TournamentId = result.Tournament.Id,
                TournamentName = result.Tournament.Name,
                TournamentDate = result.Tournament.StartDate,
                TournamentEndDate = result.Tournament.EndDate,
                StatsEligible = result.Tournament.StatsEligible,
                TournamentType = result.Tournament.TournamentType.Value,
                Points = result.Points,
                SideCutId = result.SideCutId,
                SideCutName = result.SideCut != null
                    ? result.SideCut.Name
                    : null,
                IsRookie = false // attached from bowlerStats below
            });

        var currentProgressionResults = _tournaments
            .Where(tournament => tournament.SeasonId == seasonId)
            .SelectMany(tournament => tournament.Results, (tournament, result) => new BoyProgressionResultDto
            {
                BowlerId = result.BowlerId,
                BowlerName = result.Bowler.Name,
                BowlerDateOfBirth = result.Bowler.DateOfBirth,
                BowlerGender = result.Bowler.Gender == null
                    ? null
                    : result.Bowler.Gender.Value,
                TournamentId = tournament.Id,
                TournamentName = tournament.Name,
                TournamentDate = tournament.StartDate,
                TournamentEndDate = tournament.EndDate,
                StatsEligible = tournament.StatsEligible,
                TournamentType = tournament.TournamentType.Value,
                Points = result.Points,
                SideCutId = null,
                SideCutName = null,
                IsRookie = false // attached from bowlerStats below
            });

        // EF can't translate a set operation over a query with a client-evaluated collection
        // navigation projection (SelectMany over Tournament.Results), so each side is materialized
        // separately and unioned client-side rather than via a provider-level Concat/UNION ALL.
        // A season's result count is small, so this isn't a performance concern.
        var historicalResults = await historicalProgressionResults.ToListAsync(cancellationToken);
        var currentResults = await currentProgressionResults.ToListAsync(cancellationToken);

        var rawProgressionResults = historicalResults
            .Concat(currentResults)
            .OrderBy(result => result.TournamentDate)
            .ToList();

        var isRookieByBowlerId = bowlerStats.ToDictionary(stat => stat.BowlerId, stat => stat.IsRookie);

        var bowlerOfTheYearProgressions = rawProgressionResults
            .ConvertAll(result => result with { IsRookie = isRookieByBowlerId.GetValueOrDefault(result.BowlerId) })
;

        var bowlerOfTheYearRaces = _bowlerOfTheYearRaceCalculator.CalculateAllProgressions(bowlerOfTheYearProgressions);

        var seasonSummary = _seasonStatsCalculator.CalculateSeasonStatsSummary(
            bowlerStats, numberOfGames, numberOfTournaments, numberOfEntries);

        var scholarshipPrizeMoney = await _tournaments
            .Where(tournament => tournament.SeasonId == seasonId
                && (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated))
            .SelectMany(tournament => tournament.Results)
            .Where(result => result.IsScholarship)
            .SumAsync(result => result.PrizeMoney, cancellationToken);

        // Side cash is part of the season's winnings, so its SMART share belongs here too.
        var scholarshipSideMoney = await appDbContext.TournamentPrizeLists.AsNoTracking()
            .Where(list => _tournaments.Any(tournament => tournament.Id == list.TournamentId
                && tournament.SeasonId == seasonId
                && (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)))
            .SelectMany(list => list.SidePrizes)
            .Where(prize => prize.CountsAsEarnings && prize.IsScholarship)
            .SumAsync(prize => prize.Amount ?? 0m, cancellationToken);

        var scholarshipFundMoney = await appDbContext.SidePrizeFunds.AsNoTracking()
            .Where(fund => _tournaments.Any(tournament => tournament.Id == fund.TournamentId
                && tournament.SeasonId == seasonId
                && (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)))
            .SelectMany(fund => fund.Winners)
            .Where(winner => winner.IsScholarship)
            .SumAsync(winner => winner.Amount, cancellationToken);

        return new SeasonStatsDto
        {
            ScholarshipPrizeMoney = scholarshipPrizeMoney + scholarshipSideMoney + scholarshipFundMoney,
            Season = season,
            SeasonsWithStats = [.. seasonsWithStats.OrderByDescending(s => s.EndDate)],
            BowlerStats = bowlerStats,
            BowlerOfTheYearRaces = bowlerOfTheYearRaces,
            Summary = seasonSummary,
            MinimumNumberOfGames = numberOfGames,
            MinimumNumberOfTournaments = numberOfTournaments,
            MinimumNumberOfEntries = numberOfEntries
        };
    }

    // Every saved Series payout in the season, summed per bowler. About 100 rows at most, so the sum runs here.
    private async Task<Dictionary<BowlerId, decimal>> ReadSeriesWinningsAsync(
        SeasonId seasonId,
        CancellationToken cancellationToken)
    {
        var payouts = await appDbContext.Series.AsNoTracking()
            .Where(series => series.SeasonId == seasonId)
            .SelectMany(series => series.Payouts, (_, payout) => new { payout.BowlerId, payout.Amount })
            .ToListAsync(cancellationToken);

        return payouts
            .GroupBy(payout => payout.BowlerId)
            .ToDictionary(group => group.Key, group => group.Sum(payout => payout.Amount));
    }
}