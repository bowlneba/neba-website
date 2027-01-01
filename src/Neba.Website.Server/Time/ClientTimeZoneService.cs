using Microsoft.JSInterop;

using NodaTime;
using NodaTime.TimeZones;

namespace Neba.Website.Server.Time;

internal sealed class ClientTimeZoneService(IJSRuntime jsRuntime, ILogger<ClientTimeZoneService> logger)
    : IClientTimeZoneService, IAsyncDisposable
{
    // A time the clocks repeat is the second (standard time) one; a time they skip throws.
    private static readonly ZoneLocalMappingResolver ClockResolver =
        Resolvers.CreateMappingResolver(Resolvers.ReturnLater, Resolvers.ThrowWhenSkipped);

    private IJSObjectReference? _module;
    private DateTimeZone? _timeZone;

    public async Task<DateTimeOffset> ToLocalAsync(DateTimeOffset utc)
    {
        var timeZone = await GetTimeZoneAsync();
        return Instant.FromDateTimeOffset(utc).InZone(timeZone).ToDateTimeOffset();
    }

    public async Task<DateTimeOffset> ToUtcAsync(DateTime local)
    {
        var timeZone = await GetTimeZoneAsync();
        return LocalDateTime.FromDateTime(local).InZone(timeZone, ClockResolver).ToInstant().ToDateTimeOffset();
    }

    private async Task<DateTimeZone> GetTimeZoneAsync()
    {
        if (_timeZone is not null)
        {
            return _timeZone;
        }

        try
        {
            _module ??= await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/browser-time.js");
            var timeZoneId = await _module.InvokeAsync<string>("getTimeZoneId");
            _timeZone = DateTimeZoneProviders.Tzdb.GetZoneOrNull(timeZoneId)
                ?? throw new TimeZoneNotFoundException($"Unknown browser time zone '{timeZoneId}'.");
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TimeZoneNotFoundException)
        {
            logger.LogClientTimeZoneResolutionFailed(ex);
            _timeZone = DateTimeZone.Utc;
        }

        return _timeZone;
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException ex)
            {
                // Circuit already gone — nothing to clean up.
                logger.LogClientTimeZoneModuleDisposeSkipped(ex);
            }
        }
    }
}

internal static partial class ClientTimeZoneServiceLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Failed to resolve the client's browser time zone; falling back to UTC.")]
    public static partial void LogClientTimeZoneResolutionFailed(this ILogger<ClientTimeZoneService> logger, Exception exception);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Skipped disposing the browser time zone module; the circuit had already disconnected.")]
    public static partial void LogClientTimeZoneModuleDisposeSkipped(this ILogger<ClientTimeZoneService> logger, Exception exception);
}