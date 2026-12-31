using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrizeListReports;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.MakePrizeList;

internal sealed class MakePrizeListEndpoint(
    Messaging.ICommandHandler<MakePrizeListCommand, SavedPrizeListCopies> commandHandler)
    : Endpoint<MakePrizeListRequest, MadePrizeListResponse>
{
    public override void Configure()
    {
        Put("{tournamentId}/prize-list/saved-copies");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManagePrizeList.PolicyName);
        PreProcessor<NoStorePreProcessor<MakePrizeListRequest>>();

        Description(description => description
            .WithName("MakePrizeList")
            .WithTags("Admin")
            // The request is all route values; a PUT would otherwise ask for a JSON body.
            .Accepts<MakePrizeListRequest>("*/*")
            .Produces<MadePrizeListResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError),
            clearDefaults: true);
    }

    public override async Task HandleAsync(MakePrizeListRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new MakePrizeListCommand { TournamentId = new TournamentId(req.TournamentId) }, ct);

        if (result.IsError)
        {
            await PrizeListResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new MadePrizeListResponse
            {
                Public = ToResponse(result.Value.Public),
                Usbc = ToResponse(result.Value.Usbc)
            },
            ct);
    }

    // Just made from what is saved, so it is up to date.
    private static SavedPrizeListCopyResponse ToResponse(SavedPrizeListCopy copy)
        => new() { ArtifactId = copy.ArtifactId.ToString(), MadeAtUtc = copy.MadeAtUtc, IsOutOfDate = false };
}
