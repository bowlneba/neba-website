namespace Neba.Website.Server.Time;

/// <summary>The league's own time zone, for times tied to a bowling center and not to the visitor.</summary>
internal static class EasternTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    public static DateTimeOffset From(DateTimeOffset time) => TimeZoneInfo.ConvertTime(time, Zone);
}
