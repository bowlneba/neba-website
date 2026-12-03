using ErrorOr;

using Neba.Api.Contacts.Domain;

namespace Neba.Api.Geography;

/// <summary>Looks an address up on a map service.</summary>
internal interface IAddressGeocoder
{
    /// <summary>
    /// Returns the possible matches, which may be none. Returns <see cref="GeocodingErrors.NotAvailable"/> when the
    /// service is not configured or cannot answer.
    /// </summary>
    Task<ErrorOr<IReadOnlyList<AddressMatch>>> SearchAsync(AddressSearch search, CancellationToken cancellationToken);
}

/// <summary>The address to look up. The street carries no unit.</summary>
internal sealed record AddressSearch
{
    public required string Street { get; init; }

    public string? City { get; init; }

    public required string Region { get; init; }

    public string? PostalCode { get; init; }

    public required Country Country { get; init; }
}

/// <summary>One possible match.</summary>
internal sealed record AddressMatch
{
    private const string StreetAddressType = "Address";
    private const string PartialMatchCode = "UpHierarchy";

    // The website's column sizes.
    private const int MaxStreetLength = 100;
    private const int MaxCityLength = 50;

    public required string FormattedAddress { get; init; }

    public required string Street { get; init; }

    public required string City { get; init; }

    public required string Region { get; init; }

    public required string PostalCode { get; init; }

    public required string CountryCode { get; init; }

    public required Coordinates Coordinates { get; init; }

    public required string Confidence { get; init; }

    public IReadOnlyCollection<string> MatchCodes { get; init; } = [];

    public required string Type { get; init; }

    public bool IsPartial
        => MatchCodes.Contains(PartialMatchCode, StringComparer.OrdinalIgnoreCase);

    /// <summary>Only a full street address that forms a valid US or Canadian address may be picked.</summary>
    public bool CanBeSelected
        => !IsPartial
            && string.Equals(Type, StreetAddressType, StringComparison.OrdinalIgnoreCase)
            && Street.Length <= MaxStreetLength
            && City.Length <= MaxCityLength
            && !ToAddress().IsError;

    public ErrorOr<Address> ToAddress()
        => Country.TryFromValue(CountryCode, out var country)
            ? Address.CreateInRegion(Street, null, City, country, Region, PostalCode, Coordinates)
            : AddressErrors.InvalidRegion;
}

internal static class GeocodingErrors
{
    public static readonly Error NotAvailable =
        Error.Failure(
            code: "AddressLookup.NotAvailable",
            description: "Address lookup is not available.");
}
