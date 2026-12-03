using Bogus;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management;

namespace Neba.TestFactory.Management;

internal static class ManagementModuleFactory
{
    public const string ValidName = "Addresses";
    public const string ValidGroup = ManagementGroups.Bowlers;
    public const string ValidRoute = "/management/addresses";
    public const string ValidIcon = "home_pin";
    public static readonly Permissions ValidPermission = Permissions.GetUsers;

    public static ManagementModule Create(
        string? name = null,
        string? group = null,
        string? route = null,
        string? icon = null,
        Permissions? permission = null)
        => new()
        {
            Name = name ?? ValidName,
            Group = group ?? ValidGroup,
            Route = route ?? ValidRoute,
            Icon = icon ?? ValidIcon,
            Permission = permission ?? ValidPermission,
        };

    /// <summary>A module that is a link of its own: no group.</summary>
    public static ManagementModule CreateWithoutGroup(
        string? name = null,
        string? route = null,
        string? icon = null,
        Permissions? permission = null)
        => Create(name: name, route: route, icon: icon, permission: permission) with { Group = null };

    public static IReadOnlyCollection<ManagementModule> Bogus(int count, int? seed = null)
    {
        // Counted per call, not with Faker.UniqueIndex, which is shared by the process and would change a seed's output.
        var index = 0;
        var faker = new Faker<ManagementModule>()
            .CustomInstantiator(f => Create(
                name: f.Commerce.Department(1),
                route: $"/management/{f.Lorem.Slug()}-{index++}",
                permission: f.PickRandom<Permissions>(Permissions.List)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}