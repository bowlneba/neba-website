using Neba.Api.Contacts.Domain;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.TestFactory.Management;

public static class RegionOptionFactory
{
    public static RegionOption Create(string? code = null, string? name = null)
        => new(code ?? UsState.Connecticut.Value, name ?? UsState.Connecticut.Name);

    // Fixed lists, so no Bogus.
    public static IReadOnlyList<RegionOption> CreateUsStates()
        => [.. UsState.List.Select(state => new RegionOption(state.Value, state.Name))];

    public static IReadOnlyList<RegionOption> CreateCanadianProvinces()
        => [.. CanadianProvince.List.Select(province => new RegionOption(province.Value, province.Name))];
}
