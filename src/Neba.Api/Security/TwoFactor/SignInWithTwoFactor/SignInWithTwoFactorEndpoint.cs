using System.Globalization;

using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.SignInWithTwoFactor;
using Neba.Api.RateLimiting;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed class SignInWithTwoFactorEndpoint(
    Messaging.ICommandHandler<SignInWithTwoFactorCommand, SignInWithTwoFactorDto> commandHandler)
    : Endpoint<SignInWithTwoFactorRequest, SignInWithTwoFactorResponse>
{
    public override void Configure()
    {
        Post("login/two-factor");
        Group<SecurityEndpointGroup>();

        // The group applies the "public" limit; this endpoint's stricter policy replaces it.
        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TwoFactorSignInPolicy));

        AllowAnonymous();
        PreProcessor<NoStorePreProcessor<SignInWithTwoFactorRequest>>();

        Description(description => description
            .WithName("SignInWithTwoFactor")
            .WithTags("Public")
            .Produces<SignInWithTwoFactorResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests));
    }

    public override async Task HandleAsync(SignInWithTwoFactorRequest req, CancellationToken ct)
    {
        var command = new SignInWithTwoFactorCommand
        {
            UserId = Ulid.Parse(req.SignIn.UserId, CultureInfo.InvariantCulture),
            Challenge = req.SignIn.Challenge,
            Code = req.SignIn.Code,
            IsRecoveryCode = req.SignIn.IsRecoveryCode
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
        await Send.OkAsync(new SignInWithTwoFactorResponse
        {
            AccessToken = dto.Tokens.AccessToken,
            RefreshToken = dto.Tokens.RefreshToken,
            ExpiresAt = dto.Tokens.ExpiresAt,
            UserId = dto.UserId.ToString(),
            Email = dto.Email
        }, ct);
    }
}