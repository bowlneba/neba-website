namespace Neba.Website.Server.Time;

internal static class ClientTimeZoneServiceExtensions
{
    extension(IClientTimeZoneService service)
    {
        /// <summary>
        /// Converts <paramref name="utc"/> to the viewer's local time zone, or returns <see langword="null"/> when it has no value.
        /// </summary>
        public async Task<DateTimeOffset?> ToLocalOrNullAsync(DateTimeOffset? utc)
            => utc is { } value ? await service.ToLocalAsync(value) : null;

        /// <summary>
        /// Converts <paramref name="local"/> from the viewer's local time zone to UTC, or returns
        /// <see langword="null"/> when that time does not exist because daylight saving skips it.
        /// </summary>
        public async Task<DateTimeOffset?> ToUtcOrNullAsync(DateTime local, ILogger logger)
        {
            try
            {
                return await service.ToUtcAsync(local);
            }
            catch (ArgumentException ex)
            {
                logger.LogLocalTimeSkipped(ex);
                return null;
            }
        }
    }
}

internal static partial class ClientTimeZoneServiceExtensionsLogMessages
{
    [LoggerMessage(Level = LogLevel.Debug, Message = "A local time falls in the hour daylight saving skips, so it was not converted.")]
    public static partial void LogLocalTimeSkipped(this ILogger logger, Exception exception);
}
