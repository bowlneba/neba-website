namespace Neba.Api.Features.Memberships.Domain;

/// <summary>A membership year: the calendar year a yearly membership ends in. Dates are Eastern.</summary>
internal static class MembershipYear
{
    private const int MonthsShown = 14;

    /// <summary>The Eastern date at <paramref name="instant"/>.</summary>
    public static DateOnly Today(DateTimeOffset instant)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, EasternTimeZone.Instance).DateTime);

    /// <summary>The newest year staff can pick: next year from 1 November.</summary>
    public static int LatestSelectable(DateOnly today)
        => today.Month >= MembershipRules.YearlyRolloverMonth ? today.Year + 1 : today.Year;

    /// <summary>Today, or 31 December of a year that has ended.</summary>
    public static DateOnly AsOf(int year, DateOnly today)
    {
        var yearEnd = new DateOnly(year, 12, 31);

        return today < yearEnd ? today : yearEnd;
    }

    /// <summary>The first day of each month shown: November of the year before through December.</summary>
    public static IReadOnlyList<DateOnly> MonthStarts(int year)
    {
        var first = new DateOnly(year - 1, MembershipRules.YearlyRolloverMonth, 1);

        return [.. Enumerable.Range(0, MonthsShown).Select(offset => first.AddMonths(offset))];
    }

    /// <summary>
    /// Members by the end of the month, or by <paramref name="today"/> in the current month.
    /// Null for a month that has not started.
    /// </summary>
    public static int? CountByMonth(IReadOnlyCollection<DateOnly> firstStarts, DateOnly monthStart, DateOnly today)
    {
        if (monthStart > today)
        {
            return null;
        }

        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var cutoff = monthEnd < today ? monthEnd : today;

        return firstStarts.Count(start => start <= cutoff);
    }
}
