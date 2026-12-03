using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

internal static class LegacySoftwareAddressRowFactory
{
    public const bool ValidVerified = true;
    public const bool ValidDeceased = false;

    // For missing coordinates, use `with { Latitude = null, Longitude = null }`.
    public static LegacySoftwareAddressRow Create(
        string? street = null,
        string? city = null,
        string? state = null,
        string? zip = null,
        decimal? latitude = null,
        decimal? longitude = null,
        bool? verified = null,
        bool? deceased = null)
        => new(
            Street: street ?? LegacyBowlerRowFactory.ValidStreet,
            City: city ?? LegacyBowlerRowFactory.ValidCity,
            State: state ?? LegacyBowlerRowFactory.ValidState,
            Zip: zip ?? LegacyBowlerRowFactory.ValidZip,
            Latitude: latitude ?? LegacyAddressWriteRowFactory.ValidLatitude,
            Longitude: longitude ?? LegacyAddressWriteRowFactory.ValidLongitude,
            Verified: verified ?? ValidVerified,
            Deceased: deceased ?? ValidDeceased);
}
