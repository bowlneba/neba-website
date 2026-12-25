using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Tournaments.GetTournamentSideCuts;

namespace Neba.Api.Features.Tournaments.GetTournamentSideCuts;

internal sealed class GetTournamentSideCutsSummary
    : Summary<GetTournamentSideCutsEndpoint>
{
    public GetTournamentSideCutsSummary()
    {
        Summary = "Gets a tournament's side cuts.";
        Description = "Gets the side cuts one tournament has, with their priorities and ratios. Requires the "
                      + "Tournaments.SetSideCuts permission.";

        Response<CollectionResponse<TournamentSideCutResponse>>(200, "The tournament's side cuts.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<TournamentSideCutResponse>
            {
                Items = [new TournamentSideCutResponse { SideCutId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E", Name = "Senior", Priority = 1, Ratio = 7 }]
            });
        Response<Microsoft.AspNetCore.Http.HttpValidationProblemDetails>(400, "Tournament ID is not a ULID.", "application/problem+json");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tournaments.SetSideCuts permission.");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(404, "Tournament was not found.", "application/problem+json");
    }
}