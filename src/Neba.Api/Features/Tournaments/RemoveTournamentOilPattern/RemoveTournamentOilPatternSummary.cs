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
        Response(400, "Tournament ID failed structural validation.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tournaments.SetLanePattern permission.");
        Response(404, "Tournament was not found.");
    }
}
