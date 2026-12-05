using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.TurnOffTwoFactor;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed class TurnOffTwoFactorEndpoint(Messaging.ICommandHandler<TurnOffTwoFactorCommand, TurnOffTwoFactorDto> commandHandler)
    : Endpoint<TurnOffTwoFactorRequest, TurnOffTwoFactorResponse>
{
    public override void Configure()
    {
        // 200 with a body, unlike other deletes: turning off replaces the caller's tokens. 204 means already off.
        Delete("me/two-factor");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<TurnOffTwoFactorRequest>>();

        Description(description => description
            .WithName("TurnOffTwoFactor")
            .WithTags("Authenticated")
            .Produces<TurnOffTwoFactorResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(TurnOffTwoFactorRequest req, CancellationToken ct)
    {
        // The user comes from the token, never the body, so a caller can only change their own account.
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var command = new TurnOffTwoFactorCommand
        {
            UserId = userId,
            Password = req.Proof.Password,
            Code = req.Proof.Code,
            IsRecoveryCode = req.Proof.IsRecoveryCode
        };

        var result = await commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            await TwoFactorResultSender.SendAsync(
                result.FirstError, failure => AddError(failure), Send.ErrorsAsync, Send.UnauthorizedAsync, ct);
            // Stryker disable once Statement
            return;
        }

        if (result.Value.Session is not { } session)
        {
            await Send.NoContentAsync(ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(new TurnOffTwoFactorResponse
        {
            AccessToken = session.Tokens.AccessToken,
            RefreshToken = session.Tokens.RefreshToken,
            ExpiresAt = session.Tokens.ExpiresAt,
            UserId = session.UserId.ToString(),
            Email = session.Email
        }, ct);
    }
}