using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Bowlers.Fines;

internal static class FinesModule
{
    public const string Route = "/management/fines";

    public const string ListRoute = Route + "/list";

    /// <summary>The value of <c>Permissions.ViewFines.PolicyName</c>, which an attribute cannot read.</summary>
    public const string Policy = "Permission:Fines.View";

    /// <summary>Every unpaid fine. Home and a complete tournament's fines page link here.</summary>
    public const string UnpaidHref = Route + "?status=" + FineStatusValues.Unpaid;

    public static readonly ManagementModule Module = new()
    {
        Name = "Fines",
        Group = ManagementGroups.Bowlers,
        Route = Route,
        Icon = "receipt_long",
        Permission = Permissions.ViewFines,
    };
}
