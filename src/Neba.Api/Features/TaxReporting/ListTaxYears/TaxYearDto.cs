namespace Neba.Api.Features.TaxReporting.ListTaxYears;

internal sealed record TaxYearDto
{
    public required int Year { get; init; }

    public decimal? ThresholdAmount { get; init; }

    public required bool IsCurrent { get; init; }
}
