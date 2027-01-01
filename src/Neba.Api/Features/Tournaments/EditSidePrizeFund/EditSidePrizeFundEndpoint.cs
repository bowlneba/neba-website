using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.EditSidePrizeFund;

internal sealed class EditSidePrizeFundEndpoint(Messaging.ICommandHandler<EditSidePrizeFundCommand, Updated> commandHandler)
    : Endpoint<EditSidePrizeFundRequest>
{
    public override void Configure()
    {
        Put("{tournamentId}/side-prize-funds/{fundId}");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManageSideFunds.PolicyName);
        PreProcessor<NoStorePreProcessor<EditSidePrizeFundRequest>>();

        Description(description => description
            .WithName("EditSidePrizeFund")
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

    public override async Task HandleAsync(EditSidePrizeFundRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new EditSidePrizeFundCommand
            {
                TournamentId = new TournamentId(req.TournamentId),
                FundId = new SidePrizeFundId(req.FundId),
                Fund = req.Fund.ToDefinition()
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
