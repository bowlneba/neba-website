using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

/// <summary>Asks for one bowler's earnings sources in a year. Not cached.</summary>
internal sealed record GetBowlerYearlyEarningsQuery : IQuery<ErrorOr<BowlerYearlyEarningsDto>>
{
    public required int Year { get; init; }

    public required BowlerId BowlerId { get; init; }
}
