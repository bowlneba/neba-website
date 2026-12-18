namespace Neba.Api.Legacy.Tournaments.Complete;

// TEMPORARY: remove when registrations move to the website.
internal static partial class SyncPaidEntryCountJobLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "No website tournament found for legacy id {LegacyTournamentId}; skipping paid entry count sync.")]
    public static partial void LogLegacyTournamentNotSyncedForPaidEntryCount(this ILogger<SyncPaidEntryCountJob> logger, int legacyTournamentId);

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Legacy tournament {LegacyTournamentId} is not a Baker; skipping paid entry count sync.")]
    public static partial void LogLegacyPaidEntryCountSkippedNotBaker(this ILogger<SyncPaidEntryCountJob> logger, int legacyTournamentId);

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Legacy tournament {LegacyTournamentId} is still Scheduled; skipping paid entry count sync. Re-run it after completion.")]
    public static partial void LogLegacyPaidEntryCountSkippedNotFinished(this ILogger<SyncPaidEntryCountJob> logger, int legacyTournamentId);

    [LoggerMessage(Level = LogLevel.Error,
        Message = "Paid entry count for legacy tournament {LegacyTournamentId} was refused: {ErrorCode}")]
    public static partial void LogLegacyPaidEntryCountRefused(this ILogger<SyncPaidEntryCountJob> logger, int legacyTournamentId, string errorCode);

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Recorded {PaidEntryCount} paid entries for legacy tournament {LegacyTournamentId}.")]
    public static partial void LogLegacyPaidEntryCountRecorded(this ILogger<SyncPaidEntryCountJob> logger, int legacyTournamentId, int paidEntryCount);
}
