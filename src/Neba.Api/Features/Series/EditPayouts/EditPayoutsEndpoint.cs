using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Series.EditPayouts;
using Neba.Api.Features.Series.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Series.EditPayouts;

internal sealed class EditPayoutsEndpoint(Messaging.ICommandHandler<EditPayoutsCommand, Updated> commandHandler)
    : Endpoint<EditPayoutsRequest>
{
    private readonly Messaging.ICommandHandler<EditPayoutsCommand, Updated> _commandHandler = commandHandler;

    public override void Configure()
    {
        Put("{id}/payouts");
        Group<SeriesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Series")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManagePayouts.PolicyName);

        Description(description => description
            .WithName("EditPayouts")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(EditPayoutsRequest req, CancellationToken ct)
    {
        var result = await _commandHandler.HandleAsync(
            new EditPayoutsCommand
            {
                SeriesId = new SeriesId(req.Id),
                Version = req.Payouts.Version,
                Amounts = [.. req.Payouts.Amounts.Select(a => new SeriesPayoutAmountDefinition { Position = a.Position, Amount = a.Amount })],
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
