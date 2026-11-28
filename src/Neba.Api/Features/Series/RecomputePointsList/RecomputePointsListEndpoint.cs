using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Series.RecomputePointsList;
using Neba.Api.Features.Series.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Series.RecomputePointsList;

internal sealed class RecomputePointsListEndpoint(Messaging.ICommandHandler<RecomputePointsListCommand, Updated> commandHandler)
    : Endpoint<RecomputePointsListRequest>
{
    private readonly Messaging.ICommandHandler<RecomputePointsListCommand, Updated> _commandHandler = commandHandler;

    public override void Configure()
    {
        Post("{id}/points-list/recomputations");
        Group<SeriesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Series")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditSeries.PolicyName);

        Description(description => description
            .WithName("RecomputePointsList")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(RecomputePointsListRequest req, CancellationToken ct)
    {
        var result = await _commandHandler.HandleAsync(
            new RecomputePointsListCommand
            {
                SeriesId = new SeriesId(req.Id),
                Version = req.Recomputation.Version,
                ConfirmResetOfficial = req.Recomputation.ConfirmResetOfficial,
            }, ct);

        if (result.IsError)
        {
            await SeriesAdvancementResultSender.SendAsync(result.Errors, failure => AddError(failure), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
