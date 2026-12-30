using System.Data;

using Dapper;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Legacy.Tournaments;

internal static class LegacySquadSettings
{
    /// <summary>Copies games per squad and the squad cut ratio; the software stores 0 or less for none.</summary>
    public static async Task ApplyAsync(
        IDbConnection legacyConnection, Tournament tournament, int legacyTournamentId, CancellationToken ct)
    {
        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var row = await legacyConnection.QuerySingleOrDefaultAsync<LegacySquadSettingsRow>(
            new CommandDefinition(
                "SELECT GamesPerSquad, CutRatio FROM Tournaments WHERE Id = @Id",
                new { Id = legacyTournamentId },
                cancellationToken: ct));
#pragma warning restore DAP005

        if (row is not null)
        {
            // Values the website cannot hold become null, so this cannot fail.
            _ = tournament.SetSquadSettings(
                row.GamesPerSquad >= 1 ? (short)row.GamesPerSquad : null,
                row.CutRatio is >= 1 and <= 99.9m ? row.CutRatio : null,
                finalsRatio: null,
                finalsFormat: null);
        }
    }
}

internal sealed record LegacySquadSettingsRow(int GamesPerSquad, decimal CutRatio);