using System.Data;

using Dapper;

namespace Neba.Api.Legacy.Registrations;

// The Software clears unpaid check-ins when a tournament completes. The website keeps those on purpose.
internal static class LegacyCompletedSquads
{
    public static async Task<HashSet<int>> ReadAsync(IDbConnection legacyConnection)
    {
        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var squadIds = await legacyConnection.QueryAsync<int>(
            """
            SELECT
                squad.Id
            FROM
                (
                    SELECT Id, TournamentId FROM Squads_SinglesSquad
                    UNION ALL
                    SELECT Id, TournamentId FROM Squads_TeamSquad
                ) squad
            INNER JOIN Tournaments tournament ON tournament.Id = squad.TournamentId
            WHERE
                tournament.Completed = 1
            """);
#pragma warning restore DAP005

        return [.. squadIds];
    }
}