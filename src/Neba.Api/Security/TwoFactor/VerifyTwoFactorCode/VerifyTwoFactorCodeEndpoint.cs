using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.VerifyTwoFactorCode;
using Neba.Api.RateLimiting;

namespace Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;

internal sealed class VerifyTwoFactorCodeEndpoint(
    Messaging.ICommandHandler<VerifyTwoFactorCodeCommand, VerifyTwoFactorCodeDto> commandHandler)
    : Endpoint<VerifyTwoFactorCodeRequest, VerifyTwoFactorCodeResponse>
{
    public override void Configure()
    {
        // 200, not 201: the reply holds a token pair and there is no address to fetch it from again.
        Post("me/two-factor/verifications");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.RecentTwoFactorCodePolicy));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<VerifyTwoFactorCodeRequest>>();

        Description(description => description
            .WithName("VerifyTwoFactorCode")
            .WithTags("Authenticated")
            .Produces<VerifyTwoFactorCodeResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests));
    }

    public override async Task HandleAsync(VerifyTwoFactorCodeRequest req, CancellationToken ct)
    {
        // The user comes from the token, never the body, so a caller can only verify their own code.
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var result = await commandHandler.HandleAsync(new VerifyTwoFactorCodeCommand
        {
            UserId = userId,
            Code = req.Verification.Code,
            IsRecoveryCode = req.Verification.IsRecoveryCode
        }, ct);

        if (result.IsError)
        {
            await TwoFactorResultSender.SendAsync(
                result.FirstError, failure => AddError(failure), Send.ErrorsAsync, Send.UnauthorizedAsync, ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new VerifyTwoFactorCodeResponse
        {
            AccessToken = dto.Tokens.AccessToken,
            RefreshToken = dto.Tokens.RefreshToken,
            ExpiresAt = dto.Tokens.ExpiresAt,
            UserId = dto.UserId.ToString(),
            Email = dto.Email
        }, ct);
    }
}
