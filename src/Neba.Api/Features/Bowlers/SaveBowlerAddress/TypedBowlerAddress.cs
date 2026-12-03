using Neba.Api.Contacts.Domain;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

internal sealed record TypedBowlerAddress
{
    public required string Street { get; init; }

    public required string City { get; init; }

    public required string Region { get; init; }

    public required Country Country { get; init; }

    public required string PostalCode { get; init; }
}
