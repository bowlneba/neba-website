namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The filing dates for a tax year, in Eastern time.</summary>
internal static class TaxFilingCalendar
{
    /// <summary>The first day a return can be prepared when returns are real.</summary>
    public static DateOnly PrepareOpensOn(int taxYear) => new(taxYear + 1, 1, 1);

    /// <summary>The day mail is ordered for every bowler who has not consented.</summary>
    public static DateOnly AutomaticMailOn(int taxYear) => new(taxYear + 1, 1, 25);

    /// <summary>The last day to send for mailed copies, at 10:00 AM Eastern.</summary>
    public static DateOnly SendBy(int taxYear) => new(taxYear + 1, 1, 31);

    /// <summary>MISC: March 31. NEC: January 31, moved past a weekend to the next Monday.</summary>
    public static DateOnly IrsDeadline(TaxForm form, int taxYear)
    {
        ArgumentNullException.ThrowIfNull(form);

        return form == TaxForm.Nec1099
            ? PastWeekend(new DateOnly(taxYear + 1, 1, 31))
            : new DateOnly(taxYear + 1, 3, 31);
    }

    public static bool IsAutomaticMailDue(int taxYear, DateTimeOffset now)
        => EasternDate(now) >= AutomaticMailOn(taxYear);

    public static bool CanPrepare(int taxYear, DateTimeOffset now, bool filesRealReturns)
        => !filesRealReturns || EasternDate(now) >= PrepareOpensOn(taxYear);

    private static DateOnly PastWeekend(DateOnly date)
        => date.DayOfWeek switch
        {
            DayOfWeek.Saturday => date.AddDays(2),
            DayOfWeek.Sunday => date.AddDays(1),
            _ => date,
        };

    private static DateOnly EasternDate(DateTimeOffset instant)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, EasternTimeZone.Instance).DateTime);
}