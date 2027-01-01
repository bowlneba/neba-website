using FastEndpoints;

namespace Neba.Api.Features.Tournaments.DeleteTournament;

internal sealed class DeleteTournamentSummary : Summary<DeleteTournamentEndpoint>
{
    public DeleteTournamentSummary()
    {
        Summary = "Deletes a tournament.";
        Description = "Permanently deletes the tournament, its sponsor links, oil pattern assignments, and unpaid registrations. " +
                      "Returns 204 whether or not a tournament with the given ID existed, so callers cannot use this " +
                      "endpoint to probe for tournament existence. Refuses with 409 if the tournament has recorded " +
                      "championship, entry, result, or match play history, if fines were given or paid at it, if a side prize fund has saved winners, if it has paid registrations, or if the tournament is a " +
                      "Stage in a Series (remove it from the Series first). Requires the Tournaments.DeleteTournament permission.";

        Response(204, "Tournament deleted, or no tournament existed with the given ID.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tournaments.DeleteTournament permission.");
        Response(409, "The tournament has recorded championship, entry, result, or match play history, has fines, side prize fund winners or paid registrations, or is a Stage in a Series, and cannot be deleted. Also returned while someone else is saving its side prize funds; try again.");
    }
}