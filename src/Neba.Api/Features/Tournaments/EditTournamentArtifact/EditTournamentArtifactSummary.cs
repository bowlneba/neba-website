using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.EditTournamentArtifact;

internal sealed class EditTournamentArtifactSummary
    : Summary<EditTournamentArtifactEndpoint>
{
    private const string ExampleId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public EditTournamentArtifactSummary()
    {
        Summary = "Changes an artifact's name, category, audience or squad.";
        Description = "Requires the Tournaments.EditArtifacts permission.";

        ExampleRequest = new EditTournamentArtifactRequest
        {
            TournamentId = ExampleId,
            ArtifactId = ExampleId,
            Artifact = new TournamentArtifactInput
            {
                Name = "Final standings",
                Category = ArtifactCategoryValues.Results,
                Audience = ArtifactAudienceValues.Public
            }
        };

        Response(204, "The artifact was changed.");
        Response<ProblemDetails>(400, "The request is not well formed.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Tournaments.EditArtifacts permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The artifact was not found.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "The squad is not part of the tournament.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
