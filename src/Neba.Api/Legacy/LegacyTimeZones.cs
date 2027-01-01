namespace Neba.Api.Legacy;

/// <summary>
/// The Eastern zone in the form Hangfire schedules take; all conversions use NebaTime. Deleted along with the rest of Legacy/ at Software sunset.
/// </summary>
internal static class LegacyTimeZones
{
    /// <summary>
    /// U.S. Eastern time: the zone of every date and time stored in the Software's database.
    /// </summary>
    public static TimeZoneInfo Eastern { get; } = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
}