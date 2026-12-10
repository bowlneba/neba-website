namespace Neba.Api.Features.TaxReporting;

/// <summary>A year's counts and total. Earner count and total include left-out bowlers; the at-or-over counts do not.</summary>
internal sealed record YearlyEarningsOverview(
    int EarnerCount, int AtOrOverCount, int AtOrOverWithoutSsnCount, int LeftOutCount, decimal TotalEarnings)
{
    public static YearlyEarningsOverview None { get; } = new(0, 0, 0, 0, 0m);
}
