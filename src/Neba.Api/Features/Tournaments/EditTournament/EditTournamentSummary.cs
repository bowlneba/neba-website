using FastEndpoints;

using Neba.Api.Contracts.Tournaments.EditTournament;

namespace Neba.Api.Features.Tournaments.EditTournament;

internal sealed class EditTournamentSummary : Summary<EditTournamentEndpoint>
{
    public EditTournamentSummary()
    {
        Summary = "Edits a tournament.";
        Description = "Replaces the tournament's editable fields (name, type, dates, venue, entry fee, added money, registration URL, logo, and lane pattern categories). A type change can replace the side cuts, or delete them for a team type. The categories are ignored while the tournament has an oil pattern. The season is re-derived from the submitted dates. Requires the Tournaments.EditTournament permission.";

        Response<EditTournamentResponse>(200, "Tournament updated.", example: new EditTournamentResponse { SideCutsDeleted = false });
        Response(400, "Id, Name, Tournament Type, dates, entry fee, added money, or a category field failed structural validation.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tournaments.EditTournament permission.");
        Response(404, "No tournament exists with the given Id.");
        Response(409, "The specified bowling center was not found, a finished tournament's type was changed, someone else is saving its side prize funds, or another domain conflict occurred.");
        Response(422, "The submitted dates don't fall within any configured season.");
    }
}