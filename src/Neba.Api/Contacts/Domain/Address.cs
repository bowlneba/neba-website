using System.Text.RegularExpressions;

using ErrorOr;

using Neba.Api.Geography;

namespace Neba.Api.Contacts.Domain;

/// <summary>
/// Represents a postal address, including street, city, region, country, postal code, and optional coordinates.
/// </summary>
public sealed partial record Address
{
    /// <summary>
    /// Gets the street address (e.g., house number and street name).
    /// </summary>
    public string Street { get; init; } = string.Empty;

    /// <summary>
    /// Gets the unit, apartment, or suite number (optional).
    /// </summary>
    public string? Unit { get; init; }

    /// <summary>
    /// Gets the city or locality.
    /// </summary>
    public string City { get; init; } = string.Empty;

    /// <summary>
    /// Gets the region, state, or province.
    /// </summary>
    public string Region { get; init; } = string.Empty;

    /// <summary>
    /// Gets the country for the address.
    /// </summary>
    public Country Country { get; init; } = Country.UnitedStates;

    /// <summary>
    /// Gets the postal or ZIP code.
    /// </summary>
    public string PostalCode { get; init; } = string.Empty;

    /// <summary>
    /// Gets the geographic coordinates (latitude/longitude) for the address, if available.
    /// </summary>
    public Coordinates? Coordinates { get; init; }

    /// <summary>
    /// Gets an empty <see cref="Address"/> instance.
    /// </summary>
    public static Address Empty { get; } = new Address();

    /// <summary>
    /// Creates a new <see cref="Address"/> for a United States address.
    /// </summary>
    /// <param name="street">
    /// Street address (required).
    /// </param>
    /// <param name="unit">
    /// Unit, apartment, or suite number (optional).
    /// </param>
    /// <param name="city">
    /// City or locality (required).
    /// </param>
    /// <param name="state">
    /// A <see cref="UsState"/> representing the state (required).
    /// </param>
    /// <param name="zipCode">
    /// ZIP code. Must match US ZIP code formats (5 digits or 5+4). Formatting characters (dashes, spaces) will be removed when stored.
    /// </param>
    /// <param name="coordinates">
    /// Optional geographic coordinates for the address.
    /// </param>
    /// <returns>
    /// An <see cref="ErrorOr{Address}"/> containing the created <see cref="Address"/> when input
    /// is valid, or an error from <see cref="AddressErrors"/> describing the first validation failure.
    /// </returns>
    public static ErrorOr<Address> Create(
        string street,
        string? unit,
        string city,
        UsState state,
        string zipCode,
        Coordinates? coordinates = null)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (string.IsNullOrWhiteSpace(street))
        {
            return AddressErrors.StreetIsRequired;
        }

        if (string.IsNullOrWhiteSpace(city))
        {
            return AddressErrors.CityIsRequired;
        }

        if (string.IsNullOrWhiteSpace(zipCode))
        {
            return AddressErrors.PostalCodeIsRequired;
        }

        return !IsValidZipCode(zipCode)
            ? AddressErrors.InvalidPostalCode(zipCode)
            : new Address
            {
                Street = street,
                Unit = unit,
                City = city,
                Region = state.Value,
                Country = Country.UnitedStates,
                PostalCode = NormalizeZipCode(zipCode),
                Coordinates = coordinates
            };
    }

    /// <summary>
    /// Creates a new <see cref="Address"/> for a Canadian address.
    /// </summary>
    /// <param name="street">
    /// Street address (required).
    /// </param>
    /// <param name="unit">
    /// Unit, apartment, or suite number (optional).
    /// </param>
    /// <param name="city">
    /// City or locality (required).
    /// </param>
    /// <param name="province">
    /// A <see cref="CanadianProvince"/> representing the province or territory (required).
    /// </param>
    /// <param name="postalCode">
    /// Postal code. Must match Canadian postal code format (A1A 1A1 or A1A1A1). Formatting characters (spaces, dashes) will be removed when stored.
    /// </param>
    /// <param name="coordinates">
    /// Optional geographic coordinates for the address.
    /// </param>
    /// <returns>
    /// An <see cref="ErrorOr{Address}"/> containing the created <see cref="Address"/> when input
    /// is valid, or an error from <see cref="AddressErrors"/> describing the first validation failure.
    /// The returned address will have the postal code normalized to uppercase without formatting characters.
    /// </returns>
    public static ErrorOr<Address> Create(
        string street,
        string? unit,
        string city,
        CanadianProvince province,
        string postalCode,
        Coordinates? coordinates = null)
    {
        ArgumentNullException.ThrowIfNull(province);

        if (string.IsNullOrWhiteSpace(street))
        {
            return AddressErrors.StreetIsRequired;
        }

        if (string.IsNullOrWhiteSpace(city))
        {
            return AddressErrors.CityIsRequired;
        }

        if (string.IsNullOrWhiteSpace(postalCode))
        {
            return AddressErrors.PostalCodeIsRequired;
        }

        return !IsValidCanadianPostalCode(postalCode)
            ? AddressErrors.InvalidPostalCode(postalCode)
            : new Address
            {
                Street = street,
                Unit = unit,
                City = city,
                Region = province.Value,
                Country = Country.Canada,
                PostalCode = NormalizeCanadianPostalCode(postalCode),
                Coordinates = coordinates
            };
    }

    /// <summary>A copy with only the region and country; for a deceased bowler. Coordinates are cleared.</summary>
    internal Address ToRegionOnly()
        => this with
        {
            Street = string.Empty,
            Unit = null,
            City = string.Empty,
            PostalCode = string.Empty,
            Coordinates = null
        };

    /// <summary>A region-only address in <paramref name="state"/>; for a deceased bowler with no address.</summary>
    internal static Address CreateRegionOnly(UsState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        return new Address { Region = state.Value, Country = Country.UnitedStates };
    }

    /// <summary>A region-only address in <paramref name="province"/>; for a deceased bowler with no address.</summary>
    internal static Address CreateRegionOnly(CanadianProvince province)
    {
        ArgumentNullException.ThrowIfNull(province);

        return new Address { Region = province.Value, Country = Country.Canada };
    }

    /// <summary>
    /// Creates an address from a country and a region code. Trims the street, city and unit; a blank unit becomes null.
    /// </summary>
    internal static ErrorOr<Address> CreateInRegion(
        string street,
        string? unit,
        string city,
        Country country,
        string region,
        string postalCode,
        Coordinates? coordinates = null)
    {
        ArgumentNullException.ThrowIfNull(street);
        ArgumentNullException.ThrowIfNull(city);
        ArgumentNullException.ThrowIfNull(country);
        ArgumentNullException.ThrowIfNull(region);
        ArgumentNullException.ThrowIfNull(postalCode);

        var cleanUnit = string.IsNullOrWhiteSpace(unit) ? null : unit.Trim();

        return country switch
        {
            _ when country == Country.UnitedStates && UsState.TryFromValue(region, out var state)
                => Create(street.Trim(), cleanUnit, city.Trim(), state, postalCode.Trim(), coordinates),
            _ when country == Country.Canada && CanadianProvince.TryFromValue(region, out var province)
                => Create(street.Trim(), cleanUnit, city.Trim(), province, postalCode.Trim(), coordinates),
            _ => AddressErrors.InvalidRegion,
        };
    }

    /// <summary>Whether every text part matches, ignoring case and outer spaces. Coordinates are not compared.</summary>
    internal bool HasSameText(Address other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Country == other.Country
            && Same(Street, other.Street)
            && Same(Unit, other.Unit)
            && Same(City, other.City)
            && Same(Region, other.Region)
            && Same(PostalCode, other.PostalCode);

        static bool Same(string? left, string? right)
            => string.Equals(left?.Trim() ?? string.Empty, right?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsValidZipCode(string zipCode)
    {
        // Simple US ZIP code validation: 5 digits or 5 digits + 4 digits
        return ZipCodeRegex().IsMatch(zipCode);
    }

    private static string NormalizeZipCode(string zipCode)
    {
        // Remove all formatting (dashes, spaces, etc.) and store only digits
        return zipCode.Replace("-", string.Empty, StringComparison.Ordinal)
                      .Replace(" ", string.Empty, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"^\d{5}(-?\d{4})?$")]
    private static partial Regex ZipCodeRegex();

    private static bool IsValidCanadianPostalCode(string postalCode)
    {
        // Simple Canadian postal code validation: A1A 1A1 or A1A1A1
        return CanadianPostalCodeRegex().IsMatch(postalCode);
    }

    private static string NormalizeCanadianPostalCode(string postalCode)
    {
        // Remove all formatting (spaces, dashes, etc.) and convert to uppercase
        return postalCode.Replace(" ", string.Empty, StringComparison.Ordinal)
                        .Replace("-", string.Empty, StringComparison.Ordinal)
                        .ToUpperInvariant();
    }

    [GeneratedRegex(@"^[ABCEGHJ-NPRSTVXY]\d[ABCEGHJ-NPRSTV-Z] ?\d[ABCEGHJ-NPRSTV-Z]\d$",
    RegexOptions.IgnoreCase)]
    private static partial Regex CanadianPostalCodeRegex();
}

internal static class AddressErrors
{
    public static readonly Error StreetIsRequired =
        Error.Validation(
            code: "Address.StreetIsRequired",
            description: "The street address is required.");

    public static readonly Error CityIsRequired =
        Error.Validation(
            code: "Address.CityIsRequired",
            description: "The city is required.");

    public static readonly Error PostalCodeIsRequired =
        Error.Validation(
            code: "Address.PostalCodeIsRequired",
            description: "The postal code is required.");

    public static Error InvalidPostalCode(string invalidPostalCode)
        => Error.Validation(
            code: "Address.InvalidPostalCode",
            description: "The postal code is not valid.",
            metadata: new Dictionary<string, object>
            {
                { "InvalidPostalCode", invalidPostalCode }
            });

    public static readonly Error InvalidRegion =
        Error.Validation(
            code: "Address.InvalidRegion",
            description: "The state or province is not valid for the country.");

    public static readonly Error MatchNotValid =
        Error.Validation(
            code: "Address.MatchNotValid",
            description: "The picked match is no longer valid. Look the address up again.");
}