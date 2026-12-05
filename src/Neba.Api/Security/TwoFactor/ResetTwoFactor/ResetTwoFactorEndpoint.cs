using System.Globalization;

using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using FluentValidation.Results;

using Neba.Api.Contracts.Security.ResetTwoFactor;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed class ResetTwoFactorEndpoint(Messaging.ICommandHandler<ResetTwoFactorCommand, Deleted> commandHandler)
    : Endpoint<ResetTwoFactorRequest>
{
    public override void Configure()
    {
        Delete("users/{userId}/two-factor");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditUser.PolicyName);
        PreProcessor<NoStorePreProcessor<ResetTwoFactorRequest>>();

        Description(description => description
            .WithName("ResetTwoFactor")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(ResetTwoFactorRequest req, CancellationToken ct)
    {
        if (User.CallerUserId is not { } callerUserId)
        {
            await Send.UnauthorizedAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var command = new ResetTwoFactorCommand
        {
            UserId = Ulid.Parse(req.UserId, CultureInfo.InvariantCulture),
            CallerUserId = callerUserId
        };

        var result = await commandHandler.HandleAsync(command, ct);

        // Every error this command returns is a refusal.
        if (result.IsError)
        {
            var refusal = result.FirstError;
            AddError(new ValidationFailure("generalErrors", refusal.Description) { ErrorCode = refusal.Code });
            await Send.ErrorsAsync(StatusCodes.Status403Forbidden, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}