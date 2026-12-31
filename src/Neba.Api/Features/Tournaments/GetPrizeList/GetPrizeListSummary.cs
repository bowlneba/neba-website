using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.PrizeList;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.GetPrizeList;

internal sealed class GetPrizeListSummary
    : Summary<GetPrizeListEndpoint>
{
    public GetPrizeListSummary()
    {
        Summary = "Gets a tournament's prize list.";
        Description = "For staff. The saved side prizes, what the scores suggest, the place prizes and the saved printed copies.";

        ExampleRequest = new GetPrizeListRequest { TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X" };

        Response<PrizeListResponse>(200, "The prize list.");
        Response<ProblemDetails>(400, "The ID is not a 26-character ULID.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage prize lists.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
