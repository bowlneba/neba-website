using Neba.Api.Contracts.Fines;

namespace Neba.Website.Server.Tournaments.Portal.Fines;

/// <summary>The page's two lists, each by bowler and then in the order the fines were given.</summary>
internal sealed record TournamentFineLists(IReadOnlyList<BowlerFineResponse> Unpaid, IReadOnlyList<BowlerFineResponse> Settled)
{
    /// <summary>Splits the API's two lists into what is owed and what is settled.</summary>
    /// <param name="here">Fines given or paid at the tournament.</param>
    /// <param name="outstanding">Unpaid fines of the bowlers registered in it, from any tournament.</param>
    public static TournamentFineLists From(
        IEnumerable<BowlerFineResponse> here, IEnumerable<BowlerFineResponse> outstanding)
    {
        // An unpaid fine given here to a bowler registered here is in both.
        var fines = here.Concat(outstanding)
            .DistinctBy(fine => fine.Id)
            .OrderBy(fine => fine.BowlerName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(fine => fine.Id, StringComparer.Ordinal)
            .ToLookup(fine => fine.Status == FineStatusValues.Unpaid);

        return new([.. fines[true]], [.. fines[false]]);
    }

    public decimal UnpaidTotal => Unpaid.Sum(fine => fine.Amount);

    public decimal PaidAt(string tournamentId)
        => Settled.Where(fine => fine.Status == FineStatusValues.Paid && fine.PaidTournamentId == tournamentId).Sum(fine => fine.Amount);
}
