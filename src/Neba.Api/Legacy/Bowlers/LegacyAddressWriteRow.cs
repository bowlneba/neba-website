using Neba.Api.Contacts.Domain;

namespace Neba.Api.Legacy.Bowlers;

// The values written to the Software. The UPDATE and the saved synced text both come from this one set.
internal sealed record LegacyAddressWriteRow(
    string Street,
    string City,
    string State,
    string Zip,
    decimal Latitude,
    decimal Longitude)
{
    internal const int MaxStreetLength = 50;
    internal const int MaxCityLength = 50;
    private const int CoordinateDecimals = 5;

    internal const bool Verified = true;

    public bool FitsSoftwareColumns
        => Street.Length <= MaxStreetLength && City.Length <= MaxCityLength;

    public string Text
        => LegacyContactMapping.Normalize(Street, City, State, Zip);

    /// <summary>Null unless the address is a verified US address, the only kind that is sent.</summary>
    public static LegacyAddressWriteRow? FromAddress(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.Coordinates is not { } coordinates || address.Country != Country.UnitedStates)
        {
            return null;
        }

        return new LegacyAddressWriteRow(
            $"{address.Street.Trim()} {address.Unit?.Trim()}".Trim(),
            address.City.Trim(),
            address.Region,
            address.PostalCode,
            Round(coordinates.Latitude),
            Round(coordinates.Longitude));
    }

    /// <summary>Whether the Software already holds this address, its coordinates and the verified mark.</summary>
    public bool IsHeldBy(LegacySoftwareAddressRow current)
    {
        ArgumentNullException.ThrowIfNull(current);

        return string.Equals(current.Text, Text, StringComparison.Ordinal)
            && current.Latitude == Latitude
            && current.Longitude == Longitude
            && current.Verified == Verified;
    }

    private static decimal Round(double value)
        => decimal.Round((decimal)value, CoordinateDecimals, MidpointRounding.AwayFromZero);
}
