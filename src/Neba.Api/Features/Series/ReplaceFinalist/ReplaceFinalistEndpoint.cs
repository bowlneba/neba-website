using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Series.ReplaceFinalist;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Series.ReplaceFinalist;

internal sealed class ReplaceFinalistEndpoint(Messaging.ICommandHandler<ReplaceFinalistCommand, Updated> commandHandler)
    : Endpoint<ReplaceFinalistRequest>
{
    private readonly Messaging.ICommandHandler<ReplaceFinalistCommand, Updated> _commandHandler = commandHandler;

    public override void Configure()
    {
        Post("{id}/finale/replacements");
        Group<SeriesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Series")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManageFinale.PolicyName);

        Description(description => description
            .WithName("ReplaceFinalist")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(ReplaceFinalistRequest req, CancellationToken ct)
    {
        var result = await _commandHandler.HandleAsync(
            new ReplaceFinalistCommand
            {
                SeriesId = new SeriesId(req.Id),
                Version = req.Replacement.Version,
                OutgoingBowlerId = new BowlerId(req.Replacement.OutgoingBowlerId),
                IncomingBowlerId = new BowlerId(req.Replacement.IncomingBowlerId),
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
