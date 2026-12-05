using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.Login;

namespace Neba.Api.Security.Login;

internal sealed class LoginEndpoint(Messaging.ICommandHandler<LoginCommand, LoginDto> commandHandler)
    : Endpoint<LoginRequest, LoginResponse>
{
    private readonly Messaging.ICommandHandler<LoginCommand, LoginDto> _commandHandler = commandHandler;

    public override void Configure()
    {
        Post("login");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        AllowAnonymous();
        PreProcessor<NoStorePreProcessor<LoginRequest>>();

        Description(description => description
            .WithName("Login")
            .WithTags("Public")
            .Produces<LoginResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized));
    }

    public override async Task HandleAsync(LoginRequest req, CancellationToken ct)
    {
        var command = new LoginCommand { Email = req.Email, Password = req.Password };
        var result = await _commandHandler.HandleAsync(command, ct);

        if (result.IsSuccess)
        {
            var dto = result.Value;

            // Stryker disable once Statement
            await Send.OkAsync(new LoginResponse
            {
                AccessToken = dto.Tokens?.AccessToken,
                RefreshToken = dto.Tokens?.RefreshToken,
                ExpiresAt = dto.Tokens?.ExpiresAt,
                UserId = dto.UserId.ToString(),
                Email = dto.Email,
                TwoFactorChallenge = dto.TwoFactorChallenge,
            }, ct);

            // Stryker disable once Statement
            return;
        }

        await Send.UnauthorizedAsync(ct);
    }
}