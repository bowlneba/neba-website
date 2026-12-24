using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Fines.GiveFine;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Fines.GiveFine;

internal sealed class GiveFineEndpoint(Messaging.ICommandHandler<GiveFineCommand, BowlerFineId> commandHandler)
    : Endpoint<GiveFineRequest, GivenFineResponse>
{
    public override void Configure()
    {
        Post("{tournamentId}/fines");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.GiveFines.PolicyName);
        PreProcessor<NoStorePreProcessor<GiveFineRequest>>();

        Description(description => description
            .WithName("GiveFine")
            .WithTags("Admin")
            .Produces<GivenFineResponse>(StatusCodes.Status201Created)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(GiveFineRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new GiveFineCommand
            {
                TournamentId = new TournamentId(req.TournamentId),
                BowlerId = new BowlerId(req.BowlerId),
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

        // No single-fine GET exists, so 201 carries the ID and no Location, as CreateUserEndpoint does.
        // Stryker disable once Statement
        await Send.ResponseAsync(new GivenFineResponse { Id = result.Value.Value.ToString() }, StatusCodes.Status201Created, ct);
    }
}