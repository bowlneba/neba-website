using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Fines.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.UndoFinePayment;

internal sealed class UndoFinePaymentEndpoint(Messaging.ICommandHandler<UndoFinePaymentCommand, Updated> commandHandler)
    : Endpoint<UndoFinePaymentRequest>
{
    public override void Configure()
    {
        Delete("{fineId}/payment");
        Group<FinesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Fines")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.RecordFinePayments.PolicyName);
        PreProcessor<NoStorePreProcessor<UndoFinePaymentRequest>>();

        Description(description => description
            .WithName("UndoFinePayment")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(UndoFinePaymentRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new UndoFinePaymentCommand
            {
                FineId = new BowlerFineId(req.FineId),
                Version = req.Version!.Value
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