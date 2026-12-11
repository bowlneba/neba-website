namespace Neba.Website.Server.Account.TwoFactor;

internal static partial class RecentCodeGateLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "A recent two-factor code was accepted but the session cookie could not be rewritten. The circuit uses the new session.")]
    public static partial void LogSessionNotSaved(this ILogger<RecentCodeGate> logger);
}
