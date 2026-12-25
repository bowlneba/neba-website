using System.Security.Claims;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management.Bowlers.Addresses;
using Neba.Website.Server.Management.Bowlers.Fines;
using Neba.Website.Server.Management.Bowlers.Membership;
using Neba.Website.Server.Management.BowlingCenters;
using Neba.Website.Server.Management.Seasons.OilPatterns;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Management.TaxReporting.Pay;
using Neba.Website.Server.Management.Users;

namespace Neba.Website.Server.Management;

/// <summary>
/// The registered modules and tools. The sidebar, Home, the portal policy and the lock on every portal page all read them.
/// </summary>
internal sealed class ManagementModuleCatalog(
    IReadOnlyCollection<ManagementModule> modules, IReadOnlyCollection<Permissions>? toolPermissions = null)
{
    // Every real module goes here, in sidebar order. Anything under /management that no module owns is refused.
    private static readonly IReadOnlyCollection<ManagementModule> Registered =
        [
            BowlerAddressesModule.Module, MembershipModule.Module, FinesModule.Module, BowlingCentersModule.Module, OilPatternsModule.Module,
            TaxEarningsModule.Module, TaxPayModule.Module, TaxFilingModule.Module,
            UsersModule.Module
        ];

    // The sidebar's System tools that are not pages (SystemTools), so they own no address.
    private static readonly IReadOnlyCollection<Permissions> RegisteredTools =
        [Permissions.ViewBackgroundJobsDashboard, Permissions.ClearCache];

    public IReadOnlyCollection<ManagementModule> Modules => modules;

    public static ManagementModuleCatalog Create() => new(Registered, RegisteredTools);

    public IReadOnlyCollection<ManagementModule> VisibleTo(ClaimsPrincipal user)
        => [.. modules.Where(module => user.HasAnyPermission([module.Permission]))];

    /// <summary>True when <paramref name="user"/> may use at least one tool.</summary>
    public bool AnyToolVisibleTo(ClaimsPrincipal user)
        => toolPermissions is not null && user.HasAnyPermission([.. toolPermissions]);

    /// <summary>True when <paramref name="user"/> may open at least one module or use at least one tool.</summary>
    public bool AnyVisibleTo(ClaimsPrincipal user)
        => modules.Any(module => user.HasAnyPermission([module.Permission])) || AnyToolVisibleTo(user);

    /// <summary>The module that owns <paramref name="route"/>, or null. The longest match wins.</summary>
    public ManagementModule? FindOwner(string route)
        => modules.Where(module => module.Owns(route)).MaxBy(module => module.Route.Length);
}