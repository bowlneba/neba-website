using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Series.SetFinaleOrder;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Series.SetFinaleOrder;

internal sealed class SetFinaleOrderEndpoint(Messaging.ICommandHandler<SetFinaleOrderCommand, Updated> commandHandler)
    : Endpoint<SetFinaleOrderRequest>
{
    private readonly Messaging.ICommandHandler<SetFinaleOrderCommand, Updated> _commandHandler = commandHandler;

    public override void Configure()
    {
        Put("{id}/finale/finishing-order");
        Group<SeriesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Series")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManageFinale.PolicyName);

        Description(description => description
            .WithName("SetFinaleOrder")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(SetFinaleOrderRequest req, CancellationToken ct)
    {
        var result = await _commandHandler.HandleAsync(
            new SetFinaleOrderCommand
            {
                SeriesId = new SeriesId(req.Id),
                Version = req.FinishingOrder.Version,
                BowlerIds = [.. req.FinishingOrder.BowlerIds.Select(id => new BowlerId(id))],
                ConfirmChangeOfficial = req.FinishingOrder.ConfirmChangeOfficial,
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
