using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Series.EditPrizeFund;
using Neba.Api.Features.Series.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Series.EditPrizeFund;

internal sealed class EditPrizeFundEndpoint(Messaging.ICommandHandler<EditPrizeFundCommand, Updated> commandHandler)
    : Endpoint<EditPrizeFundRequest>
{
    private readonly Messaging.ICommandHandler<EditPrizeFundCommand, Updated> _commandHandler = commandHandler;

    public override void Configure()
    {
        Put("{id}/prize-fund");
        Group<SeriesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Series")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManagePayouts.PolicyName);

        Description(description => description
            .WithName("EditPrizeFund")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(EditPrizeFundRequest req, CancellationToken ct)
    {
        var result = await _commandHandler.HandleAsync(
            new EditPrizeFundCommand
            {
                SeriesId = new SeriesId(req.Id),
                Version = req.PrizeFund.Version,
                Amounts = [.. req.PrizeFund.Amounts.Select(a => new SeriesPrizeDefinition { Position = a.Position, Amount = a.Amount })],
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
