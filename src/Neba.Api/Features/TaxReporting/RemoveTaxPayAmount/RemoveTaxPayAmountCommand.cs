using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;

internal sealed record RemoveTaxPayAmountCommand : ICommand<Deleted>
{
    public required int Year { get; init; }

    public required BowlerId BowlerId { get; init; }

    public required uint Version { get; init; }

    public required FilingCaller Caller { get; init; }
}
