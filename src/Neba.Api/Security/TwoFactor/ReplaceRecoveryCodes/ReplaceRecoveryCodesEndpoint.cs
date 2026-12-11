using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed class ReplaceRecoveryCodesEndpoint(Messaging.ICommandHandler<ReplaceRecoveryCodesCommand, ReplaceRecoveryCodesDto> commandHandler)
    : Endpoint<ReplaceRecoveryCodesRequest, ReplaceRecoveryCodesResponse>
{
    public override void Configure()
    {
        // 200, not 201: the reply holds secrets shown once, and there is no address to fetch them from again.
        Post("me/two-factor/recovery-codes");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<ReplaceRecoveryCodesRequest>>();

        Description(description => description
            .WithName("ReplaceRecoveryCodes")
            .WithTags("Authenticated")
            .Produces<ReplaceRecoveryCodesResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(ReplaceRecoveryCodesRequest req, CancellationToken ct)
    {
        // The user comes from the token, never the body, so a caller can only change their own account.
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var command = new ReplaceRecoveryCodesCommand
        {
            UserId = userId,
            Password = req.Proof.Password,
            Code = req.Proof.Code,
            IsRecoveryCode = req.Proof.IsRecoveryCode,
            CallerAuthenticationMethods = User.CallerAuthenticationMethods(),
            CallerCodeAcceptedAt = User.CallerCodeAcceptedAt()
        };

        var result = await commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            await TwoFactorResultSender.SendAsync(
                result.FirstError, failure => AddError(failure), Send.ErrorsAsync, Send.UnauthorizedAsync, ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new ReplaceRecoveryCodesResponse
        {
            RecoveryCodes = dto.RecoveryCodes,
            AccessToken = dto.Tokens.AccessToken,
            RefreshToken = dto.Tokens.RefreshToken,
            ExpiresAt = dto.Tokens.ExpiresAt,
            UserId = dto.UserId.ToString(),
            Email = dto.Email
        }, ct);
    }
}