namespace Neba.Website.Server.Management.Tools;

internal static partial class SystemToolsLogMessages
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Clearing the cache failed")]
    public static partial void LogClearCacheFailed(this ILogger<SystemTools> logger, Exception exception);
}
