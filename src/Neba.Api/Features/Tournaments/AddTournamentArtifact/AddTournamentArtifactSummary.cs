using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.AddTournamentArtifact;

internal sealed class AddTournamentArtifactSummary
    : Summary<AddTournamentArtifactEndpoint>
{
    private const string ExampleId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public AddTournamentArtifactSummary()
    {
        Summary = "Adds an uploaded file to a tournament.";
        Description = "Requires the Tournaments.UploadArtifacts permission.";

        ExampleRequest = new AddTournamentArtifactRequest
        {
            TournamentId = ExampleId,
            Artifact = new TournamentArtifactInput
            {
                Name = "Final standings",
                Category = ArtifactCategoryValues.Results,
                Audience = ArtifactAudienceValues.Public
            },
            File = new TournamentArtifactFile
            {
                Container = "bowlneba-private",
                Path = "uploads/tournaments/artifacts/01JZ8K3M4N5P6Q7R8S9T0V1W2X-standings.pdf",
                ContentType = MediaTypeNames.Application.Pdf,
                SizeInBytes = 319_488
            }
        };

        Response<AddedTournamentArtifactResponse>(201, "The file was added.",
            contentType: MediaTypeNames.Application.Json,
            example: new AddedTournamentArtifactResponse { Id = ExampleId });
        Response<ProblemDetails>(400, "The request is not well formed.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Tournaments.UploadArtifacts permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "The file was not uploaded here, or the squad is not part of the tournament.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
