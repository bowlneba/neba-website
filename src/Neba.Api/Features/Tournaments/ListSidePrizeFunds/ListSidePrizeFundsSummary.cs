using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.ListSidePrizeFunds;

internal sealed class ListSidePrizeFundsSummary
    : Summary<ListSidePrizeFundsEndpoint>
{
    public ListSidePrizeFundsSummary()
    {
        Summary = "Lists a tournament's side prize funds.";
        Description = "For staff. Each fund with its money, places, saved and suggested winners, and who can win.";

        Response<SidePrizeFundsResponse>(200, "The funds.",
            contentType: MediaTypeNames.Application.Json,
            example: new SidePrizeFundsResponse
            {
                CanSaveWinners = false,
                TeamSize = 1,
                StartDate = new DateOnly(2026, 10, 3),
                EndDate = new DateOnly(2026, 10, 4),
                Funds = []
            });
        Response<ProblemDetails>(400, "The request is not well formed.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage side prize funds.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
