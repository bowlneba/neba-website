namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed record AddressLookupMatchDto
{
    public required string FormattedAddress { get; init; }

    public required string Street { get; init; }

    public required string City { get; init; }

    public required string Region { get; init; }

    public required string PostalCode { get; init; }

    public required string Country { get; init; }

    public required double Latitude { get; init; }

    public required double Longitude { get; init; }

    public required string Confidence { get; init; }

    public required bool IsPartial { get; init; }

    public required bool CanBeSelected { get; init; }

    public string? MatchToken { get; init; }
}
