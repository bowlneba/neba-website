using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Fines.RecordFinePayment;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.RecordFinePayment;

internal sealed class RecordFinePaymentEndpoint(Messaging.ICommandHandler<RecordFinePaymentCommand, Updated> commandHandler)
    : Endpoint<RecordFinePaymentRequest>
{
    public override void Configure()
    {
        Put("{fineId}/payment");
        Group<FinesEndpointGroup>();

        Options(options => options
            .WithVersionSet("Fines")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.RecordFinePayments.PolicyName);
        PreProcessor<NoStorePreProcessor<RecordFinePaymentRequest>>();

        Description(description => description
            .WithName("RecordFinePayment")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(RecordFinePaymentRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new RecordFinePaymentCommand
            {
                FineId = new BowlerFineId(req.FineId),
                Version = req.Version,
                PaidOn = req.Payment.PaidOn,
                TournamentId = req.Payment.TournamentId is { } tournamentId ? new TournamentId(tournamentId) : null,
                SquadId = req.Payment.SquadId is { } squadId ? new SquadId(squadId) : null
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