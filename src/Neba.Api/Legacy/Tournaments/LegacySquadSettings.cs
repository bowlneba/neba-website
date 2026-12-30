using System.Data;

using Dapper;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Legacy.Tournaments;

internal static class LegacySquadSettings
{
    /// <summary>Copies games per squad, both cut ratios and the finals format; the software stores 0 or less for none.</summary>
    public static async Task ApplyAsync(
        IDbConnection legacyConnection, Tournament tournament, int legacyTournamentId, CancellationToken ct)
    {
        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var row = await legacyConnection.QuerySingleOrDefaultAsync<LegacySquadSettingsRow>(
            new CommandDefinition(
                """
                SELECT t.GamesPerSquad, t.CutRatio, t.FinalsRatio, s.FinalsFormat
                FROM Tournaments t
                LEFT JOIN Tournaments_SinglesTournament s ON s.Id = t.Id
                WHERE t.Id = @Id
                """,
                new { Id = legacyTournamentId },
                cancellationToken: ct));
#pragma warning restore DAP005

        if (row is not null)
        {
            // Values the website cannot hold become null, so this cannot fail.
            _ = tournament.SetSquadSettings(
                row.GamesPerSquad >= 1 ? (short)row.GamesPerSquad : null,
                ToRatio(row.CutRatio),
                ToRatio(row.FinalsRatio),
                ToFinalsFormat(row.FinalsFormat));
        }
    }

    private static decimal? ToRatio(decimal ratio)
        => ratio is >= 1 and <= 99.9m ? ratio : null;

    // The software numbers the formats from 0. A team tournament has no row to read one from.
    private static FinalsFormat? ToFinalsFormat(int? format)
        => format switch
        {
            0 => FinalsFormat.Bracket,
            1 => FinalsFormat.Eliminator,
            _ => null,
        };
}

internal sealed record LegacySquadSettingsRow(int GamesPerSquad, decimal CutRatio, decimal FinalsRatio, int? FinalsFormat);
