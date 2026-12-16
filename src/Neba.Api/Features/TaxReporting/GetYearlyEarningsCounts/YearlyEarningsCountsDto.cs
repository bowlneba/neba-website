namespace Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

internal sealed record YearlyEarningsCountsDto
{
    public required int Year { get; init; }

    public required int EarnerCount { get; init; }

    public required int AtOrOverCount { get; init; }

    public required int AtOrOverWithoutSsnCount { get; init; }

    public required int LeftOutCount { get; init; }

    public required int TinCheckableCount { get; init; }
}