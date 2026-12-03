using ErrorOr;

using Neba.Api.Contacts.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

/// <summary>Asks the map service for possible matches. Not cached.</summary>
internal sealed record LookUpAddressQuery
    : IQuery<ErrorOr<AddressLookupDto>>
{
    public required string Street { get; init; }

    public string? City { get; init; }

    public required string Region { get; init; }

    public string? PostalCode { get; init; }

    public required Country Country { get; init; }
}
