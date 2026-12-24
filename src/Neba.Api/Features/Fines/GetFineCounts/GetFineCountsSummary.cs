using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Fines.GetFineCounts;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.GetFineCounts;

internal sealed class GetFineCountsSummary
    : Summary<GetFineCountsEndpoint>
{
    public GetFineCountsSummary()
    {
        Summary = "Counts the unpaid fines.";
        Description = "Unpaid fines from any year. Requires the Fines.View permission.";

        Response<FineCountsResponse>(200, "The counts.",
            contentType: MediaTypeNames.Application.Json,
            example: new FineCountsResponse { Unpaid = 3 });
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.View permission.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
