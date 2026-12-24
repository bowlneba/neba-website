using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Fines.EditFine;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.EditFine;

internal sealed class EditFineEndpoint(Messaging.ICommandHandler<EditFineCommand, Updated> commandHandler)
    : Endpoint<EditFineRequest>
{
    public override void Configure()
    {
        Put("{fineId}");
        Group<FinesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Fines")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditFines.PolicyName);
        PreProcessor<NoStorePreProcessor<EditFineRequest>>();

        Description(description => description
            .WithName("EditFine")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(EditFineRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new EditFineCommand
            {
                FineId = new BowlerFineId(req.FineId),
                Version = req.Version,
                FineTemplateId = new FineTemplateId(req.Fine.FineTemplateId),
                Amount = req.Fine.Amount,
                SquadId = req.Fine.SquadId is { } squadId ? new SquadId(squadId) : null,
                Note = req.Fine.Note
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