using System.Net.Mime;

using FastEndpoints;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.DeleteTournamentArtifact;

internal sealed class DeleteTournamentArtifactSummary
    : Summary<DeleteTournamentArtifactEndpoint>
{
    private const string ExampleId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public DeleteTournamentArtifactSummary()
    {
        Summary = "Deletes an artifact and its file.";
        Description = "Answers 204 when it is already gone. Requires the Tournaments.DeleteArtifacts permission.";

        ExampleRequest = new DeleteTournamentArtifactRequest { TournamentId = ExampleId, ArtifactId = ExampleId };

        Response(204, "The artifact is gone.");
        Response<ProblemDetails>(400, "An ID is not a 26-character ULID.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Tournaments.DeleteArtifacts permission.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
