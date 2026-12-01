using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;

using ErrorOr;

using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Samples;

/// <summary>
/// Development-only modules that stand in until the first real one. They borrow existing permissions, so a local Admin
/// or Webmaster can open the portal. #303 removes this folder.
/// </summary>
[ExcludeFromCodeCoverage]
internal static class SampleModules
{
    public const string PeopleRoute = "/management/samples/people";

    public const string TaxRoute = "/management/samples/tax";

    public const string PeoplePolicy = "Permission:System.GetUsers";

    public const string TaxPolicy = "Permission:BackgroundJobs.ViewDashboard";

    public static readonly ManagementModule People = new()
    {
        Name = "Sample people",
        Group = ManagementGroups.People,
        Route = PeopleRoute,
        Icon = "home_pin",
        Permission = Permissions.GetUsers,
    };

    public static readonly ManagementModule Tax = new()
    {
        Name = "Sample tax",
        Group = ManagementGroups.Tax,
        Route = TaxRoute,
        Icon = "receipt_long",
        Permission = Permissions.ViewBackgroundJobsDashboard,
    };

    public static readonly IReadOnlyCollection<ManagementModule> All = [People, Tax];
}

/// <summary>One invented person.</summary>
[ExcludeFromCodeCoverage]
internal sealed record SamplePerson(int Id, string Name, string City, string State, bool IsVerified, string Note)
{
    public static readonly IReadOnlyList<SamplePerson> All =
    [
        new(1, "Pell, Marcus", "Woburn", "MA", false, "Never checked"),
        new(2, "Ruiz, Dana", "Pawtucket", "RI", false, "Partial match"),
        new(3, "Okafor, Ben", "Groton", "CT", true, "Checked November 3"),
        new(4, "Lindqvist, Sara", "Nashua", "NH", false, "Never checked"),
        new(5, "Tran, Kevin", "Saco", "ME", true, "Checked November 9"),
        new(6, "Haddad, Nora", "Worcester", "MA", true, "Checked November 12"),
    ];
}

/// <summary>
/// The invented data cannot reach every state Home has, so the help screenshots sign in as one of these user IDs.
/// </summary>
[ExcludeFromCodeCoverage]
internal static class SampleUsers
{
    public const string NothingWaiting = "sample-nothing-waiting";

    public const string CannotCheck = "sample-cannot-check";

    public static async Task<string?> IdAsync(AuthenticationStateProvider authentication)
        => (await authentication.GetAuthenticationStateAsync()).User.FindFirstValue(ClaimTypes.NameIdentifier);
}

[ExcludeFromCodeCoverage]
internal sealed class SamplePeopleWork(AuthenticationStateProvider authentication) : IWaitingWorkSource
{
    public ManagementModule Owner => SampleModules.People;

    public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        var userId = await SampleUsers.IdAsync(authentication);

        if (userId == SampleUsers.CannotCheck)
        {
            return Error.Failure("Sample.CannotCheck", "The sample count is unavailable.");
        }

        if (userId == SampleUsers.NothingWaiting)
        {
            return Array.Empty<WaitingWork>();
        }

        IReadOnlyCollection<WaitingWork> lines =
        [
            new(
                SamplePerson.All.Count(person => !person.IsVerified),
                "sample person needs verification",
                "sample people need verification",
                SampleModules.PeopleRoute + "?status=unverified"),
        ];

        return lines.ToErrorOr();
    }
}

[ExcludeFromCodeCoverage]
internal sealed class SampleTaxWork(AuthenticationStateProvider authentication) : IWaitingWorkSource
{
    public ManagementModule Owner => SampleModules.Tax;

    public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        var userId = await SampleUsers.IdAsync(authentication);

        if (userId == SampleUsers.NothingWaiting)
        {
            return Array.Empty<WaitingWork>();
        }

        IReadOnlyCollection<WaitingWork> lines =
        [
            new(1, "sample thing keeps the year from being ready", "sample things keep the year from being ready", SampleModules.TaxRoute),
            new(0, "sample match failed", "sample matches failed", SampleModules.TaxRoute),
        ];

        return lines.ToErrorOr();
    }
}