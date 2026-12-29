using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.EditTournamentArtifact;

internal sealed class EditTournamentArtifactEndpoint(
    Messaging.ICommandHandler<EditTournamentArtifactCommand, Updated> commandHandler)
    : Endpoint<EditTournamentArtifactRequest>
{
    public override void Configure()
    {
        Put("{tournamentId}/artifacts/{artifactId}");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditTournamentArtifacts.PolicyName);
        PreProcessor<NoStorePreProcessor<EditTournamentArtifactRequest>>();

        Description(description => description
            .WithName("EditTournamentArtifact")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(EditTournamentArtifactRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new EditTournamentArtifactCommand
            {
                TournamentId = new TournamentId(req.TournamentId),
                ArtifactId = new TournamentArtifactId(req.ArtifactId),
                Details = req.Artifact.ToDetails()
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
