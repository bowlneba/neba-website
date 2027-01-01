using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.DeleteSidePrizeFund;

internal sealed class DeleteSidePrizeFundSummary
    : Summary<DeleteSidePrizeFundEndpoint>
{
    public DeleteSidePrizeFundSummary()
    {
        Summary = "Removes a side prize fund.";
        Description = "For staff. Removes the fund and its saved winners. Removing a fund that is already gone succeeds.";

        Response(204, "The fund is gone.");
        Response<ProblemDetails>(400, "The request is not well formed.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage side prize funds.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "Another save is running.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
