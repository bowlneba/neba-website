using FastEndpoints;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Tests.Security.TwoFactor;

/// <summary>
/// An endpoint behind the two-factor gate. No production endpoint uses it yet, and nothing test-only ships.
/// </summary>
internal sealed class MfaGatedEndpoint : EndpointWithoutRequest
{
    public const string Route = "/test/mfa-gated";

    public static readonly PermissionCatalog Permission = PermissionCatalog.EditUser;

    public override void Configure()
    {
        Get(Route);
        Policies(Permission.MfaPolicyName);
    }

    public override Task HandleAsync(CancellationToken ct) => Send.NoContentAsync(ct);
}