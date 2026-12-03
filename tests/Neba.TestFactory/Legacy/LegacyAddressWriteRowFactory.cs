using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

internal static class LegacyAddressWriteRowFactory
{
    public const decimal ValidLatitude = 41.76370m;
    public const decimal ValidLongitude = -72.68510m;

    public static LegacyAddressWriteRow Create(
        string? street = null,
        string? city = null,
        string? state = null,
        string? zip = null,
        decimal? latitude = null,
        decimal? longitude = null)
        => new(
            Street: street ?? LegacyBowlerRowFactory.ValidStreet,
            City: city ?? LegacyBowlerRowFactory.ValidCity,
            State: state ?? LegacyBowlerRowFactory.ValidState,
            Zip: zip ?? LegacyBowlerRowFactory.ValidZip,
            Latitude: latitude ?? ValidLatitude,
            Longitude: longitude ?? ValidLongitude);
}
