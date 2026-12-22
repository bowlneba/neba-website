using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternEndpoint(
    Messaging.ICommandHandler<DeleteOilPatternCommand, Deleted> commandHandler)
    : Endpoint<DeleteOilPatternRequest>
{
    public override void Configure()
    {
        Delete("{oilPatternId}");
        Group<OilPatternsEndpointGroup>();

        Options(options => options
            .WithVersionSet("OilPatterns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.DeleteOilPatterns.PolicyName);

        Description(description => description
            .WithName("DeleteOilPattern")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(DeleteOilPatternRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new DeleteOilPatternCommand { OilPatternId = new OilPatternId(req.OilPatternId) }, ct);

        if (result.IsError)
        {
            AddError(result.FirstError.Description);
            await Send.ErrorsAsync(StatusCodes.Status409Conflict, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
