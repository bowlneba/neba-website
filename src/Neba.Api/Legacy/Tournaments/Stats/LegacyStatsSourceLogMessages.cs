namespace Neba.Api.Legacy.Tournaments.Stats;

internal static partial class LegacyStatsSourceLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Legacy bowler {LegacyBowlerId} has more than one Stats_ResultsStats row for legacy tournament {LegacyTournamentId}; skipping SideCut for this pair - this shouldn't happen and needs manual review in the Software.")]
    public static partial void LogLegacyBowlerHasMultipleSideCutRows(this ILogger<LegacyStatsSource> logger, int legacyBowlerId, int legacyTournamentId);
}
