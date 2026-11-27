using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.Series;

internal static partial class SeriesPayoutLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId} prize fund saved: {Rows} row(s), version {Version}.")]
    public static partial void LogPrizeFundSaved(this ILogger logger, SeriesId seriesId, int rows, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: {Count} payout(s) saved, version {Version}.")]
    public static partial void LogPayoutsSaved(this ILogger logger, SeriesId seriesId, int count, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: {Count} payout(s) cleared, version {Version}.")]
    public static partial void LogPayoutsCleared(this ILogger logger, SeriesId seriesId, int count, int version);

    [LoggerMessage(Level = LogLevel.Error, Message = "Series {SeriesId}: payout cache eviction failed.")]
    public static partial void LogPayoutCacheEvictionFailed(this ILogger logger, Exception exception, SeriesId seriesId);
}
