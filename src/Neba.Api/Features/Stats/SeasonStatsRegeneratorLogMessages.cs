using Neba.Api.Features.Seasons.Domain;

namespace Neba.Api.Features.Stats;

internal static partial class SeasonStatsRegeneratorLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "No website bowler found for legacy bowler {LegacyBowlerId} while generating season stats for season {SeasonId}; skipping.")]
    public static partial void LogLegacyBowlerNotSyncedForStatsGeneration(this ILogger<SeasonStatsRegenerator> logger, int legacyBowlerId, SeasonId seasonId);
}
