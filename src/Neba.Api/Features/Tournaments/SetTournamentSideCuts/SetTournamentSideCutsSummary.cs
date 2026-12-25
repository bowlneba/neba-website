using FastEndpoints;

using Neba.Api.Contracts.Tournaments.SetTournamentSideCuts;

namespace Neba.Api.Features.Tournaments.SetTournamentSideCuts;

internal sealed class SetTournamentSideCutsSummary
    : Summary<SetTournamentSideCutsEndpoint>
{
    public SetTournamentSideCutsSummary()
    {
        Summary = "Sets a tournament's side cuts.";
        Description = "Replaces the tournament's side cuts. An empty list removes them all. Refused once the "
                      + "tournament is finished, and for a team tournament. Requires the Tournaments.SetSideCuts "
                      + "permission.";

        ExampleRequest = new SetTournamentSideCutsRequest
        {
            Id = "01JSTX1234567890ABCDEFGHJK",
            SideCuts = [new SetTournamentSideCutInput { SideCutId = "01JSTX1234567890ABCDEFGHJM", Priority = 1, Ratio = 7 }]
        };

        Response(204, "Side cuts set.");
        Response<Microsoft.AspNetCore.Http.HttpValidationProblemDetails>(400, "An ID, priority or ratio failed structural validation.", "application/problem+json");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tournaments.SetSideCuts permission.");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(404, "Tournament was not found.", "application/problem+json");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(409, "The tournament is finished or is a team tournament.", "application/problem+json");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(422, "A side cut is unknown or listed twice, or combined side cuts have different ratios.", "application/problem+json");
    }
}
