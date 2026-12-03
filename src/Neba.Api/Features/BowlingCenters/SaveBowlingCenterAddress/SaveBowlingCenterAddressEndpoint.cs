using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

internal sealed class SaveBowlingCenterAddressEndpoint(
    Messaging.ICommandHandler<SaveBowlingCenterAddressCommand, Updated> commandHandler)
    : Endpoint<SaveBowlingCenterAddressRequest>
{
    public override void Configure()
    {
        Put("{certificationNumber}/address");
        Group<BowlingCentersEndpointGroup>();

        Options(options => options
            .WithVersionSet("BowlingCenters")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.VerifyBowlingCenterAddress.PolicyName);
        PreProcessor<NoStorePreProcessor<SaveBowlingCenterAddressRequest>>();

        Description(description => description
            .WithName("SaveBowlingCenterAddress")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(SaveBowlingCenterAddressRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new SaveBowlingCenterAddressCommand
            {
                CertificationNumber = req.CertificationNumber,
                Version = req.Address.Version,
                MatchToken = req.Address.MatchToken,
                Unit = req.Address.Unit
            }, ct);

        if (result.IsError)
        {
            if (result.FirstError.Type == ErrorType.NotFound)
            {
                await Send.NotFoundAsync(ct);
                // Stryker disable once Statement
                return;
            }

            foreach (var error in result.Errors)
            {
                AddError(error.Description);
            }

            await Send.ErrorsAsync(
                result.FirstError.Type == ErrorType.Conflict
                    ? StatusCodes.Status409Conflict
                    : StatusCodes.Status422UnprocessableEntity,
                ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
