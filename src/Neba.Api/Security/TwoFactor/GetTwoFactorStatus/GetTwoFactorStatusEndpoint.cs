using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.GetTwoFactorStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

internal sealed class GetTwoFactorStatusEndpoint(
    IQueryHandler<GetTwoFactorStatusQuery, ErrorOr<TwoFactorStatusDto>> queryHandler)
    : EndpointWithoutRequest<GetTwoFactorStatusResponse>
{
    public override void Configure()
    {
        Get("me/two-factor");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(SecurityConfiguration.AuthenticatedPolicy);
        PreProcessor<NoStorePreProcessor<EmptyRequest>>();

        Description(description => description
            .WithName("GetTwoFactorStatus")
            .WithTags("Authenticated")
            .Produces<GetTwoFactorStatusResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (User.CallerUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var result = await queryHandler.HandleAsync(new GetTwoFactorStatusQuery { UserId = userId }, ct);

        // The only error is a token whose user no longer exists.
        if (result.IsError)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(new GetTwoFactorStatusResponse
        {
            IsEnabled = result.Value.IsEnabled,
            RecoveryCodesRemaining = result.Value.RecoveryCodesRemaining
        }, ct);
    }
}