using FastEndpoints;

namespace Neba.Api.Features.Tournaments.RemoveTournamentOilPattern;

internal sealed class RemoveTournamentOilPatternSummary : Summary<RemoveTournamentOilPatternEndpoint>
{
    public RemoveTournamentOilPatternSummary()
    {
        Summary = "Removes a tournament's oil pattern.";
        Description = "Removes the oil pattern and its reveal time. Succeeds when the tournament has none. Requires " +
                      "the Tournaments.SetLanePattern permission.";

        Response(204, "The tournament has no oil pattern.");
        Response<Microsoft.AspNetCore.Http.HttpValidationProblemDetails>(400, "Tournament ID failed structural validation.", "application/problem+json");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tournaments.SetLanePattern permission.");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(404, "Tournament was not found.", "application/problem+json");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(409, "Another change to the tournament's oil pattern is still running.", "application/problem+json");
    }
}
