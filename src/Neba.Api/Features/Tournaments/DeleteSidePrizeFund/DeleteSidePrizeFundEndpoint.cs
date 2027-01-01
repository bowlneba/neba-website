using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.DeleteSidePrizeFund;

internal sealed class DeleteSidePrizeFundEndpoint(Messaging.ICommandHandler<DeleteSidePrizeFundCommand, Deleted> commandHandler)
    : Endpoint<DeleteSidePrizeFundRequest>
{
    public override void Configure()
    {
        Delete("{tournamentId}/side-prize-funds/{fundId}");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManageSideFunds.PolicyName);
        PreProcessor<NoStorePreProcessor<DeleteSidePrizeFundRequest>>();

        Description(description => description
            .WithName("DeleteSidePrizeFund")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(DeleteSidePrizeFundRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new DeleteSidePrizeFundCommand
            {
                TournamentId = new TournamentId(req.TournamentId),
                FundId = new SidePrizeFundId(req.FundId)
            },
            ct);

        if (result.IsError)
        {
            await SidePrizeFundResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
