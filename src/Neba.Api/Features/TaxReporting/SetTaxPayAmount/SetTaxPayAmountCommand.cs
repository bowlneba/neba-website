using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.SetTaxPayAmount;

internal sealed record SetTaxPayAmountCommand : ICommand<SavedTaxPayAmountDto>
{
    public required int Year { get; init; }

    public required BowlerId BowlerId { get; init; }

    public required decimal Amount { get; init; }

    public required uint? ExpectedVersion { get; init; }

    public required FilingCaller Caller { get; init; }

    // Never the amount.
    public override string ToString() => BowlerId.ToString();
}
