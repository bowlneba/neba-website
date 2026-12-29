using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.AddTournamentArtifact;

internal sealed class AddTournamentArtifactEndpoint(
    Messaging.ICommandHandler<AddTournamentArtifactCommand, TournamentArtifactId> commandHandler)
    : Endpoint<AddTournamentArtifactRequest, AddedTournamentArtifactResponse>
{
    public override void Configure()
    {
        Post("{tournamentId}/artifacts");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.UploadTournamentArtifacts.PolicyName);
        PreProcessor<NoStorePreProcessor<AddTournamentArtifactRequest>>();

        Description(description => description
            .WithName("AddTournamentArtifact")
            .WithTags("Admin")
            .Produces<AddedTournamentArtifactResponse>(StatusCodes.Status201Created)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(AddTournamentArtifactRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new AddTournamentArtifactCommand
            {
                TournamentId = new TournamentId(req.TournamentId),
                Details = req.Artifact.ToDetails(),
                File = new StoredFile
                {
                    Container = req.File.Container,
                    Path = req.File.Path,
                    ContentType = req.File.ContentType,
                    SizeInBytes = req.File.SizeInBytes
                },
                AddedBy = User.CallerDisplayName
            },
            ct);

        if (result.IsError)
        {
            await TournamentArtifactResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // No single-artifact GET exists, so 201 carries the ID and no Location, as GiveFineEndpoint does.
        // Stryker disable once Statement
        await Send.ResponseAsync(new AddedTournamentArtifactResponse { Id = result.Value.Value.ToString() }, StatusCodes.Status201Created, ct);
    }
}
