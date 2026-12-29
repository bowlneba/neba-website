namespace Neba.Api.Legacy.Tournaments.Stats;

internal static partial class GenerateSeasonStatsJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "No website tournament found for legacy id {LegacyTournamentId}; skipping season stats generation.")]
    public static partial void LogLegacyTournamentNotSyncedForStatsGeneration(this ILogger<GenerateSeasonStatsJob> logger, int legacyTournamentId);
}
