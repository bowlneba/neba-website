using System.Security.Claims;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management.BowlingCenters;
using Neba.Website.Server.Management.Bowlers.Addresses;
using Neba.Website.Server.Management.Samples;

namespace Neba.Website.Server.Management;

/// <summary>
/// The registered modules. The sidebar, Home, the portal policy and the lock on every portal page all read this list.
/// </summary>
internal sealed class ManagementModuleCatalog(IReadOnlyCollection<ManagementModule> modules)
{
    // Every real module goes here, in sidebar order. Anything under /management that no module owns is refused.
    private static readonly IReadOnlyCollection<ManagementModule> Registered = [BowlerAddressesModule.Module, BowlingCentersModule.Module];

    public IReadOnlyCollection<ManagementModule> Modules => modules;

    public static ManagementModuleCatalog For(IHostEnvironment environment)
        => new(environment.IsDevelopment() ? [.. Registered, .. SampleModules.All] : Registered);

    public IReadOnlyCollection<ManagementModule> VisibleTo(ClaimsPrincipal user)
        => [.. modules.Where(module => user.HasAnyPermission([module.Permission]))];

    /// <summary>True when <paramref name="user"/> may open at least one module. Stops at the first.</summary>
    public bool AnyVisibleTo(ClaimsPrincipal user)
        => modules.Any(module => user.HasAnyPermission([module.Permission]));

    /// <summary>The module that owns <paramref name="route"/>, or null. The longest match wins.</summary>
    public ManagementModule? FindOwner(string route)
        => modules.Where(module => module.Owns(route)).MaxBy(module => module.Route.Length);
}