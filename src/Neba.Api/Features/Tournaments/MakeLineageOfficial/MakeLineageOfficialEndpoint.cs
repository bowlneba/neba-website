using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.Lineage;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.MakeLineageOfficial;

internal sealed class MakeLineageOfficialEndpoint(
    Messaging.ICommandHandler<MakeLineageOfficialCommand, Updated> commandHandler)
    : Endpoint<MakeLineageOfficialRequest>
{
    public override void Configure()
    {
        Put("{tournamentId}/lineage/official");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManageLineage.PolicyName);
        PreProcessor<NoStorePreProcessor<MakeLineageOfficialRequest>>();

        Description(description => description
            .WithName("MakeLineageOfficial")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(MakeLineageOfficialRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new MakeLineageOfficialCommand
            {
                TournamentId = new TournamentId(req.TournamentId),
                IncludeSquads = req.IncludeSquads,
                AcceptsProjected = req.AcceptsProjected
            },
            ct);

        if (result.IsError)
        {
            await LineageResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);

            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
