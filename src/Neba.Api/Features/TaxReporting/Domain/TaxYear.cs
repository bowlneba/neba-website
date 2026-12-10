using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A calendar year of earnings, in Eastern time.</summary>
internal static class TaxYear
{
    public const int MinYear = TaxYearBounds.MinYear;
    public const int MaxYear = TaxYearBounds.MaxYear;

    /// <summary>The first year the year picker lists; earlier years stay reachable by URL.</summary>
    public const int FirstListedYear = 2026;

    public static TaxYearWindow Window(int year)
        => new(new DateOnly(year, 1, 1), new DateOnly(year + 1, 1, 1));

    public static int Containing(DateTimeOffset instant)
        => TimeZoneInfo.ConvertTime(instant, EasternTimeZone.Instance).Year;

    /// <summary>Years from <see cref="FirstListedYear"/> that have a tournament or a Finale, plus the current year, newest first.</summary>
    public static IReadOnlyList<int> ListedYears(IEnumerable<int> yearsWithEvents, int currentYear)
        => [.. yearsWithEvents
            .Where(year => year is >= FirstListedYear and <= MaxYear)
            .Append(currentYear)
            .Distinct()
            .OrderDescending()];
}

/// <summary>A half-open date range: <see cref="Start"/> included, <see cref="End"/> excluded.</summary>
internal readonly record struct TaxYearWindow(DateOnly Start, DateOnly End)
{
    public bool Contains(DateOnly date)
        => date >= Start && date < End;
}