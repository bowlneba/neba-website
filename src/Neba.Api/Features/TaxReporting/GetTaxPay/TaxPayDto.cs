namespace Neba.Api.Features.TaxReporting.GetTaxPay;

internal sealed record TaxPayDto
{
    public required int Year { get; init; }

    public required decimal? Threshold { get; init; }

    public required TaxPayCompletionDto? Completion { get; init; }

    public required bool HasMarkedAmounts { get; init; }

    public required IReadOnlyList<TaxPayAmountDto> Amounts { get; init; }
}
