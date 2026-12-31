using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.Lineage;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.GetLineage;

internal sealed class GetLineageSummary
    : Summary<GetLineageEndpoint>
{
    public GetLineageSummary()
    {
        Summary = "Gets a tournament's lineage statement.";
        Description = "For staff. The amounts, the games NEBA owes the bowling center for, and the official figures.";

        ExampleRequest = new GetLineageRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

        Response<LineageResponse>(200, "The statement.");
        Response<ProblemDetails>(400, "The ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage lineage.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The tournament was cancelled.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(500, "The figures could not be read.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
