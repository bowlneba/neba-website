using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.GetTaxPay;

internal sealed record TaxPayAmountDto
{
    public required BowlerId BowlerId { get; init; }

    public required string BowlerName { get; init; }

    public required decimal Amount { get; init; }

    public required int EntryCountWhenSet { get; init; }

    public required bool IsCountChanged { get; init; }

    public required string EnteredByName { get; init; }

    public required DateTimeOffset EnteredAtUtc { get; init; }

    public required uint Version { get; init; }

    public required bool CanBeChosen { get; init; }

    public required string? ReturnStatus { get; init; }

    public required bool NeedsCorrection { get; init; }
}
