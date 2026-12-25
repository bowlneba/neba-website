using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Fines.WaiveFine;
using Neba.Api.Features.Fines.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.WaiveFine;

internal sealed class WaiveFineEndpoint(Messaging.ICommandHandler<WaiveFineCommand, Updated> commandHandler)
    : Endpoint<WaiveFineRequest>
{
    public override void Configure()
    {
        Put("{fineId}/waiver");
        Group<FinesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Fines")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.WaiveFines.PolicyName);
        PreProcessor<NoStorePreProcessor<WaiveFineRequest>>();

        Description(description => description
            .WithName("WaiveFine")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(WaiveFineRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new WaiveFineCommand
            {
                FineId = new BowlerFineId(req.FineId),
                Version = req.Version,
                Reason = req.Waiver.Reason
            },
            ct);

        if (result.IsError)
        {
            await FineResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}