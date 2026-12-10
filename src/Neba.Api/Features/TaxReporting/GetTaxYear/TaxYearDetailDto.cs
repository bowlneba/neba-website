namespace Neba.Api.Features.TaxReporting.GetTaxYear;

internal sealed record TaxYearDetailDto
{
    public required int Year { get; init; }

    public decimal? ThresholdAmount { get; init; }

    public required bool IsCurrent { get; init; }

    public required int EarnerCount { get; init; }

    public required int AtOrOverCount { get; init; }

    public required int AtOrOverWithoutSsnCount { get; init; }

    public required int LeftOutCount { get; init; }

    public required decimal TotalEarnings { get; init; }
}
