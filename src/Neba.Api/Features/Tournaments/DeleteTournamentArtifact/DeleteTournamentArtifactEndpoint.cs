using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.DeleteTournamentArtifact;

internal sealed class DeleteTournamentArtifactEndpoint(
    Messaging.ICommandHandler<DeleteTournamentArtifactCommand, Deleted> commandHandler)
    : Endpoint<DeleteTournamentArtifactRequest>
{
    public override void Configure()
    {
        Delete("{tournamentId}/artifacts/{artifactId}");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.DeleteTournamentArtifacts.PolicyName);
        PreProcessor<NoStorePreProcessor<DeleteTournamentArtifactRequest>>();

        Description(description => description
            .WithName("DeleteTournamentArtifact")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(DeleteTournamentArtifactRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new DeleteTournamentArtifactCommand
            {
                TournamentId = new TournamentId(req.TournamentId),
                ArtifactId = new TournamentArtifactId(req.ArtifactId)
            },
            ct);

        if (result.IsError)
        {
            await TournamentArtifactResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
