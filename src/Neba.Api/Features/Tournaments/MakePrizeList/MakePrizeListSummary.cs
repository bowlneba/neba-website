using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.PrizeList;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.MakePrizeList;

internal sealed class MakePrizeListSummary
    : Summary<MakePrizeListEndpoint>
{
    public MakePrizeListSummary()
    {
        Summary = "Makes a tournament's prize list.";
        Description = "For staff. Prints the public list and the USBC copy from what is saved and keeps both with the tournament.";

        ExampleRequest = new MakePrizeListRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

        Response<MadePrizeListResponse>(200, "Both copies were made.");
        Response<ProblemDetails>(400, "The ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage prize lists.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The tournament is not open for prizes, nothing is saved yet, or another save is running.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
