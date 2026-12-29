using System.Globalization;

using Microsoft.EntityFrameworkCore;
using Microsoft.FeatureManagement;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Stats.Domain;
using Neba.Api.Features.Tournaments.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Legacy.Tournaments.Stats;

// Regenerates the *entire season* a tournament belongs to, not just that tournament - delete every
// existing bowler_season_stats row for the season, then recompute from scratch, "as if the rows
// never existed." See the plan's Decision Recap for why this is season-scoped rather than
// tournament-scoped, and why Place/PrizeMoney/Points come from the website's own TournamentResult
// (already synced by SyncTournamentResultsJob, which this job is always chained after) rather than
// raw legacy Stats_ResultsStats.
internal sealed class GenerateSeasonStatsJob(
    AppDbContext db,
    SeasonStatsBuilder builder,
    IFeatureManager features,
    IFusionCache cache,
    IDomainEventPublisher domainEventPublisher,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<GenerateSeasonStatsJob> logger)
{
    public async Task SyncAsync(int legacyTournamentId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        var tournament = await db.Set<Tournament>()
            .SingleOrDefaultAsync(t => t.LegacyId == legacyTournamentId, ct);
        if (tournament is null)
        {
            await NotifyUnlinkedTournamentAsync(legacyTournamentId, ct);
            return;
        }

        var season = await db.Seasons.SingleAsync(s => s.Id == tournament.SeasonId, ct);

        var existing = await db.BowlerSeasonStats.Where(s => s.SeasonId == season.Id).ToListAsync(ct);
        db.BowlerSeasonStats.RemoveRange(existing);

        var build = await builder.BuildAsync(season, await features.ReadStatsSourcesAsync(), ct);

        var unmappedLegacyBowlerIds = await AddBowlerSeasonStatsAsync(season.Id, build.Results, build.UnmappedBowlers, ct);

        await db.SaveChangesAsync(ct);

        await cache.RemoveByTagAsync(CacheDescriptors.Stats.SeasonTag(season.Id), token: ct);

        // Series subscribes (Stats never references Series). Fires on every regeneration.
        domainEventPublisher.Publish(new SeasonStatsGenerated { SeasonId = season.Id });

        if (unmappedLegacyBowlerIds.Count > 0)
        {
            var alert = new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Unmapped bowlers in season stats generation",
                "The season was regenerated, but these legacy bowlers have no matching website bowler (no Bowler.LegacyId match) and were left out of its stats. Re-trigger stats generation after they are linked.",
                new Dictionary<string, string>
                {
                    ["SeasonId"] = season.Id.ToString(),
                    ["UnmappedBowlerCount"] = unmappedLegacyBowlerIds.Count.ToString(CultureInfo.InvariantCulture),
                    ["LegacyBowlerIds"] = DiscordFieldFormatter.JoinIds(unmappedLegacyBowlerIds)
                });

            await manualInterventionNotifier.NotifyAsync(alert, ct);
        }
    }

    private Task NotifyUnlinkedTournamentAsync(int legacyTournamentId, CancellationToken ct)
    {
        logger.LogLegacyTournamentNotSyncedForStatsGeneration(legacyTournamentId);

        var alert = new DiscordAlert(
            DiscordAlertSeverity.Critical,
            "Season stats generation could not be matched",
            "A legacy tournament was reported for season stats generation, but no website tournament is linked to it (no Tournament.LegacyId match). Stats were not generated. Re-fire the stats update after the tournament is linked.",
            new Dictionary<string, string>
            {
                ["LegacyTournamentId"] = legacyTournamentId.ToString(CultureInfo.InvariantCulture)
            });

        return manualInterventionNotifier.NotifyAsync(alert, ct);
    }

    private async Task<List<int>> AddBowlerSeasonStatsAsync(
        SeasonId seasonId,
        IReadOnlyCollection<SeasonStatsResult> computedResults,
        IReadOnlyDictionary<BowlerId, int> unmappedBowlers,
        CancellationToken ct)
    {
        var unmappedLegacyBowlerIds = new List<int>();

        foreach (var result in computedResults)
        {
            if (unmappedBowlers.TryGetValue(result.BowlerId, out var legacyBowlerId))
            {
                logger.LogLegacyBowlerNotSyncedForStatsGeneration(legacyBowlerId, seasonId);
                unmappedLegacyBowlerIds.Add(legacyBowlerId);
                continue;
            }

            await db.BowlerSeasonStats.AddAsync(new BowlerSeasonStats
            {
                SeasonId = seasonId,
                BowlerId = result.BowlerId,
                IsMember = result.IsMember,
                IsRookie = result.IsRookie,
                IsSenior = result.IsSenior,
                IsSuperSenior = result.IsSuperSenior,
                IsWoman = result.IsWoman,
                IsYouth = result.IsYouth,
                EligibleTournaments = result.EligibleTournaments,
                TotalTournaments = result.TotalTournaments,
                EligibleEntries = result.EligibleEntries,
                TotalEntries = result.TotalEntries,
                Cashes = result.Cashes,
                Finals = result.Finals,
                TotalGames = result.TotalGames,
                TotalPinfall = result.TotalPinfall,
                FieldAverage = result.FieldAverage,
                QualifyingHighGame = result.QualifyingHighGame,
                HighBlock = result.HighBlock,
                HighFinish = result.HighFinish,
                AverageFinish = result.AverageFinish,
                MatchPlayWins = result.MatchPlayWins,
                MatchPlayLosses = result.MatchPlayLosses,
                MatchPlayGames = result.MatchPlayGames,
                MatchPlayPinfall = result.MatchPlayPinfall,
                MatchPlayHighGame = result.MatchPlayHighGame,
                BowlerOfTheYearPoints = result.BowlerOfTheYearPoints,
                SeniorOfTheYearPoints = result.SeniorOfTheYearPoints,
                SuperSeniorOfTheYearPoints = result.SuperSeniorOfTheYearPoints,
                WomanOfTheYearPoints = result.WomanOfTheYearPoints,
                YouthOfTheYearPoints = result.YouthOfTheYearPoints,
                TournamentWinnings = result.TournamentWinnings,
                CupEarnings = result.CupEarnings,
                Credits = result.Credits,
                LastUpdatedUtc = result.LastUpdatedUtc
            }, ct);
        }

        return unmappedLegacyBowlerIds;
    }
}