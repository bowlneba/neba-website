using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Authorization;
using Neba.Api.ErrorHandling;

namespace Neba.Api.Security.Infrastructure.Authorization;

/// <summary>
/// Answers a refusal that a fresh code would fix with a 403 carrying its own problem code, so the website can
/// tell it from a missing permission. Everything else goes to the default handler.
/// </summary>
internal sealed class RecentTwoFactorCodeAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public Task HandleAsync(
        RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(authorizeResult);

        // Only the requirement that a code would satisfy failed, so the caller holds the permission. A caller
        // without it has a failed permission requirement too and gets the plain 403.
        if (authorizeResult.Forbidden
            && authorizeResult.AuthorizationFailure is { FailedRequirements: var failed }
            && failed.Any()
            && failed.All(requirement => requirement is MfaRequirement))
        {
            context.Response.Headers.CacheControl = "no-store";

            return RecentCodeRequired().ExecuteAsync(context);
        }

        return _default.HandleAsync(next, context, policy, authorizeResult);
    }

    /// <summary>The refusal the website answers by asking for a code.</summary>
    public static IResult RecentCodeRequired()
        => Results.Problem(
            detail: "This action needs a recent two-factor code.",
            statusCode: StatusCodes.Status403Forbidden,
            title: ErrorHandlingConfiguration.TitleFor(StatusCodes.Status403Forbidden),
            extensions: new Dictionary<string, object?> { ["code"] = AuthenticationMethods.RecentCodeRequiredProblemCode });
}
