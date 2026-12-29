using System.Diagnostics.CodeAnalysis;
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

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Stats;

/// <summary>Replaces a season's stored stats with freshly worked out ones.</summary>
[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Each parameter is a separate injected service; a wrapper would only hide the count.")]
internal sealed class SeasonStatsRegenerator(
    AppDbContext db,
    SeasonStatsBuilder builder,
    IFeatureManager features,
    IKeyedLockProvider locks,
    IFusionCache cache,
    IDomainEventPublisher domainEventPublisher,
    IManualInterventionNotifier notifier,
    ILogger<SeasonStatsRegenerator> logger)
{
    private const int FirstSeasonYear = 2026;
    private static readonly TimeSpan LockWait = TimeSpan.FromMinutes(1);

    public async Task RegenerateAsync(SeasonId seasonId, CancellationToken ct)
    {
        using var held = await locks.TryAcquireAsync($"season-stats:{seasonId}", LockWait, ct)
            ?? throw new InvalidOperationException($"Another stats run holds season {seasonId}.");

        var season = await db.Seasons.SingleAsync(s => s.Id == seasonId, ct);

        // 2019 to 2025 are stored; the website does not hold the records to work them out again.
        if (season.EndDate.Year < FirstSeasonYear)
        {
            await AlertNotRegeneratedAsync($"Seasons before {FirstSeasonYear} are not worked out again.", season, ct);
            return;
        }

        var build = await builder.BuildAsync(season, await features.ReadStatsSourcesAsync(), ct);
        if (build.Stops.Count > 0)
        {
            await AlertNotRegeneratedAsync(DiscordFieldFormatter.JoinLines(build.Stops), season, ct);
            return;
        }

        // The whole season is replaced, as if the rows never existed.
        var existing = await db.BowlerSeasonStats.Where(s => s.SeasonId == season.Id).ToListAsync(ct);
        db.BowlerSeasonStats.RemoveRange(existing);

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

            await notifier.NotifyAsync(alert, ct);
        }
    }

    private Task AlertNotRegeneratedAsync(string reason, Season season, CancellationToken ct)
    {
        var alert = new DiscordAlert(
            DiscordAlertSeverity.Critical,
            "Season stats not regenerated",
            reason,
            new Dictionary<string, string>
            {
                ["SeasonId"] = season.Id.ToString(),
                ["Season"] = season.Description,
            });

        return notifier.NotifyAsync(alert, ct);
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