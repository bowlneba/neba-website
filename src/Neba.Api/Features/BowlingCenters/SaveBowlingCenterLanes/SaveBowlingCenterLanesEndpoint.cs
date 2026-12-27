using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterLanes;

internal sealed class SaveBowlingCenterLanesEndpoint(
    Messaging.ICommandHandler<SaveBowlingCenterLanesCommand, Updated> commandHandler)
    : Endpoint<SaveBowlingCenterLanesRequest>
{
    public override void Configure()
    {
        Put("{certificationNumber}/lanes");
        Group<BowlingCentersEndpointGroup>();

        Options(options => options
            .WithVersionSet("BowlingCenters")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditBowlingCenterLanes.PolicyName);
        PreProcessor<NoStorePreProcessor<SaveBowlingCenterLanesRequest>>();

        Description(description => description
            .WithName("SaveBowlingCenterLanes")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(SaveBowlingCenterLanesRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new SaveBowlingCenterLanesCommand
            {
                CertificationNumber = req.CertificationNumber,
                Version = req.Lanes.Version,
                Ranges = [.. req.Lanes.Ranges.Select(range => new SaveBowlingCenterLanesCommandRange
                {
                    StartLane = range.StartLane,
                    EndLane = range.EndLane,
                    PinFallType = range.PinFallType
                })]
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
