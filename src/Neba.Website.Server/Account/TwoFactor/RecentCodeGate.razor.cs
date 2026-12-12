namespace Neba.Website.Server.Account.TwoFactor;

internal static partial class RecentCodeGateLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "A recent two-factor code was accepted but the session cookie could not be rewritten. The circuit uses the new session.")]
    public static partial void LogSessionNotSaved(this ILogger<RecentCodeGate> logger);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "The action failed after a recent two-factor code was accepted. The prompt is closed and the caller gets its first refusal.")]
    public static partial void LogActionFailedAfterCode(this ILogger<RecentCodeGate> logger, Exception ex);
}
