using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Neba.Api.Contracts.Security.Authorization;

/// <summary>
/// Resolves dynamic <c>"Permission:{value}"</c> policy names to a policy requiring a
/// <see cref="PermissionRequirement"/>, and <c>"MfaPermission:{value}"</c> names to one that also requires an
/// <see cref="MfaRequirement"/>, falling back to <see cref="DefaultAuthorizationPolicyProvider"/>
/// for every other policy name.
/// </summary>
public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    : IAuthorizationPolicyProvider
{
    private const string Prefix = "Permission:";
    private const string MfaPrefix = "MfaPermission:";
    private readonly DefaultAuthorizationPolicyProvider _fallback = new(options);

    /// <inheritdoc />
    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        ArgumentNullException.ThrowIfNull(policyName);

        return policyName switch
        {
            _ when policyName.StartsWith(Prefix, StringComparison.Ordinal)
                => Task.FromResult<AuthorizationPolicy?>(RequirePermission(policyName[Prefix.Length..]).Build()),
            _ when policyName.StartsWith(MfaPrefix, StringComparison.Ordinal)
                => Task.FromResult<AuthorizationPolicy?>(
                    RequirePermission(policyName[MfaPrefix.Length..]).AddRequirements(new MfaRequirement()).Build()),
            _ => _fallback.GetPolicyAsync(policyName)
        };
    }

    private static AuthorizationPolicyBuilder RequirePermission(string permission)
        => new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(permission));

    /// <inheritdoc />
    public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
        => _fallback.GetDefaultPolicyAsync();

    /// <inheritdoc />
    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
        => _fallback.GetFallbackPolicyAsync();
}