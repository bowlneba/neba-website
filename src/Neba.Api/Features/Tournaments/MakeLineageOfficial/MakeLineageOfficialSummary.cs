using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.Lineage;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.MakeLineageOfficial;

internal sealed class MakeLineageOfficialSummary
    : Summary<MakeLineageOfficialEndpoint>
{
    public MakeLineageOfficialSummary()
    {
        Summary = "Makes a tournament's lineage statement official.";
        Description = "For staff. Stores the figures and saves the PDF as a staff-only artifact, replacing the last one.";

        ExampleRequest = new MakeLineageOfficialRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            IncludeSquads = true,
            AcceptsProjected = false
        };

        Response(204, "The statement was saved.");
        Response<ProblemDetails>(400, "The ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage lineage.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "A figure is missing or still projected, or a save is running.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(500, "The statement could not be saved.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
