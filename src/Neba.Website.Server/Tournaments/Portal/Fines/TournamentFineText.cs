using Neba.Api.Contracts.Fines;
using Neba.Website.Server.Fines;

namespace Neba.Website.Server.Tournaments.Portal.Fines;

/// <summary>Where a fine was given and how it was settled, as one tournament's page says it.</summary>
internal static class TournamentFineText
{
    /// <summary>"Given on Squad 1, Saturday, 10:00 AM", "Given here" or "Given at Fall Classic, October 10, 2026".</summary>
    public static string Given(BowlerFineResponse fine, string tournamentId, IReadOnlyList<PortalSquad> squads)
    {
        if (fine.GivenTournamentId != tournamentId)
        {
            return "Given at " + fine.GivenTournamentName + ", " + FineDisplay.Date(fine.GivenTournamentStartDate);
        }

        return squads.FirstOrDefault(squad => squad.Id == fine.GivenSquadId) is { } given
            ? "Given on " + given.Name + ", " + given.When
            : "Given here";
    }

    /// <summary>"Paid January 16, 2027, Squad 2", "Waived. The reason", or null while unpaid.</summary>
    public static string? Settled(BowlerFineResponse fine, string tournamentId, IReadOnlyList<PortalSquad> squads)
    {
        if (fine.Status == FineStatusValues.Waived)
        {
            return "Waived. " + fine.WaiveReason;
        }

        if (fine.PaidOn is not { } paidOn)
        {
            return null;
        }

        var paid = "Paid " + FineDisplay.Date(paidOn) + ", ";

        if (fine.PaidTournamentId is null)
        {
            return paid + "between tournaments";
        }

        return fine.PaidTournamentId == tournamentId
            ? paid + (squads.FirstOrDefault(squad => squad.Id == fine.PaidSquadId)?.Name ?? "Finals")
            : paid + "at " + fine.PaidTournamentName;
    }
}
