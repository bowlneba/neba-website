using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.SavePrizeList;

internal sealed class SavePrizeListEndpoint(Messaging.ICommandHandler<SavePrizeListCommand, Updated> commandHandler)
    : Endpoint<SavePrizeListRequest>
{
    public override void Configure()
    {
        Put("{tournamentId}/prize-list");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManagePrizeList.PolicyName);
        PreProcessor<NoStorePreProcessor<SavePrizeListRequest>>();

        Description(description => description
            .WithName("SavePrizeList")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(SavePrizeListRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new SavePrizeListCommand
            {
                TournamentId = new TournamentId(req.TournamentId),
                SidePrizes =
                [
                    .. req.PrizeList.SidePrizes.Select(p => new SidePrizeDefinition(
                        SidePrizeKind.FromValue(p.Kind),
                        p.BallReason is { } reason ? BallPrizeReason.FromValue(reason) : null,
                        new BowlerId(p.BowlerId),
                        p.Amount,
                        p.IsScholarship))
                ],
                HighSideCutTotal = req.PrizeList.HighSideCutTotal,
                PlaceMarks =
                [
                    .. req.PrizeList.PlaceMarks.Select(m => new PlaceScholarshipMark(new BowlerId(m.BowlerId), m.IsScholarship))
                ]
            },
            ct);

        if (result.IsError)
        {
            await PrizeListResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
