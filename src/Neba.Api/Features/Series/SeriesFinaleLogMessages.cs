using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.Series;

internal static partial class SeriesFinaleLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: finalist {OutgoingBowlerId} replaced by {IncomingBowlerId}, version {Version}.")]
    public static partial void LogFinalistReplaced(this ILogger logger, SeriesId seriesId, BowlerId outgoingBowlerId, BowlerId incomingBowlerId, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: Finale order saved, version {Version}.")]
    public static partial void LogFinaleOrderSet(this ILogger logger, SeriesId seriesId, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: Official Finale reopened by an order change, version {Version}.")]
    public static partial void LogFinaleReopened(this ILogger logger, SeriesId seriesId, int version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Series {SeriesId}: Finale marked official, version {Version}.")]
    public static partial void LogFinaleOfficial(this ILogger logger, SeriesId seriesId, int version);
}
