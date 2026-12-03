using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

/// <summary>Asks for one living bowler's address. Not cached.</summary>
internal sealed record GetBowlerAddressQuery
    : IQuery<ErrorOr<BowlerAddressDto>>
{
    public required BowlerId BowlerId { get; init; }
}
