using Neba.Api.Contacts.Domain;

namespace Neba.Api.Contacts;

// Structural checks shared by the request validators that take a country and region.
internal static class AddressRegions
{
    public static bool IsCountry(string? country)
        => country is not null && Country.TryFromValue(country, out _);

    public static bool IsRegionOf(string? country, string? region)
    {
        if (country is null || region is null || !Country.TryFromValue(country, out var known))
        {
            return false;
        }

        return known == Country.UnitedStates
            ? UsState.TryFromValue(region, out _)
            : CanadianProvince.TryFromValue(region, out _);
    }
}
