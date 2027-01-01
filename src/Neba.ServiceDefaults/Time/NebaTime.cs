using NodaTime;
using NodaTime.TimeZones;

namespace Neba.ServiceDefaults.Time;

/// <summary>
/// NEBA's clock: U.S. Eastern time. Instants are stored in UTC; every Eastern date or time comes from here.
/// The zone rules ship with NodaTime, so they do not depend on the machine's time zone data.
/// </summary>
public static class NebaTime
{
    // A time the clocks skip moves forward by the gap; a time they repeat is the second (standard time) one.
    private static readonly ZoneLocalMappingResolver ClockResolver =
        Resolvers.CreateMappingResolver(Resolvers.ReturnLater, Resolvers.ReturnForwardShifted);

    /// <summary>The Eastern zone.</summary>
    public static DateTimeZone Zone { get; } = DateTimeZoneProviders.Tzdb["America/New_York"];

    /// <summary><paramref name="instant"/> on the Eastern clock, with the offset in force then.</summary>
    public static DateTimeOffset ToEastern(DateTimeOffset instant)
        => Instant.FromDateTimeOffset(instant).InZone(Zone).ToDateTimeOffset();

    /// <summary>The Eastern calendar date at <paramref name="instant"/>.</summary>
    public static DateOnly DateOf(DateTimeOffset instant)
        => DateOnly.FromDateTime(ToEastern(instant).DateTime);

    /// <summary>The Eastern date and clock time at <paramref name="instant"/>.</summary>
    public static (DateOnly Date, TimeOnly Time) DateAndTimeOf(DateTimeOffset instant)
    {
        var eastern = ToEastern(instant).DateTime;

        return (DateOnly.FromDateTime(eastern), TimeOnly.FromDateTime(eastern));
    }

    /// <summary>The Eastern calendar date now.</summary>
    public static DateOnly Today(TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        return DateOf(clock.GetUtcNow());
    }

    /// <summary>The instant at which an Eastern clock reads <paramref name="clockTime"/>.</summary>
    public static DateTimeOffset FromEasternClock(DateTime clockTime)
        => LocalDateTime.FromDateTime(clockTime).InZone(Zone, ClockResolver).ToDateTimeOffset();
}
