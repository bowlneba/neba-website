using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed class ConfirmTwoFactorSetupEndpoint(Messaging.ICommandHandler<ConfirmTwoFactorSetupCommand, ConfirmTwoFactorSetupDto> commandHandler)
    : Endpoint<ConfirmTwoFactorSetupRequest, ConfirmTwoFactorSetupResponse>
{
    public override void Configure()
    {
        Put("me/two-factor");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<ConfirmTwoFactorSetupRequest>>();

        Description(description => description
            .WithName("ConfirmTwoFactorSetup")
            .WithTags("Authenticated")
            .Produces<ConfirmTwoFactorSetupResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(ConfirmTwoFactorSetupRequest req, CancellationToken ct)
    {
        // The user comes from the token, never the body, so a caller can only change their own account.
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var command = new ConfirmTwoFactorSetupCommand
        {
            UserId = userId,
            Code = req.Confirmation.Code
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
        await Send.OkAsync(new ConfirmTwoFactorSetupResponse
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