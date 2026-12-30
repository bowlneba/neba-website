using System.Data;

using Dapper;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Legacy.Tournaments.Stats;

internal sealed class LegacyStatsSource(
    AppDbContext db,
    IDbConnection legacyConnection)
    : ISoftwareStatsSource
{
    // The Software's code for a round robin match.
    private const int RoundRobinRound = 999;

    public async Task<SoftwareStats> ReadAsync(Season season, IReadOnlyCollection<BowlerId> websiteBowlers, CancellationToken ct)
    {
        // Half-open interval: Season.StartDate/EndDate are DateOnly, legacy Tournaments.Start/End are datetime.
        var seasonStart = season.StartDate.ToDateTime(TimeOnly.MinValue);
        var seasonEndExclusive = season.EndDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var tournamentIdByLegacyId = await db.Tournaments
            .Where(tournament => tournament.SeasonId == season.Id && tournament.LegacyId != null)
            .Select(tournament => new { LegacyId = tournament.LegacyId!.Value, tournament.Id })
            .ToDictionaryAsync(tournament => tournament.LegacyId, tournament => tournament.Id, ct);
        var (qualifyingStats, matchPlayStats) = await FetchTournamentStatsAsync([.. tournamentIdByLegacyId.Keys]);

        var bowlerIdByLegacyId = await db.Bowlers
            .Where(bowler => bowler.LegacyId != null)
            .Select(bowler => new { LegacyId = bowler.LegacyId!.Value, bowler.Id })
            .ToDictionaryAsync(bowler => bowler.LegacyId, bowler => bowler.Id, ct);

        var websiteBowlerIds = websiteBowlers.ToHashSet();
        var legacyBowlerIds = qualifyingStats.Select(q => q.BowlerId)
            .Concat(matchPlayStats.Select(m => m.BowlerId))
            .Concat(bowlerIdByLegacyId.Where(entry => websiteBowlerIds.Contains(entry.Value)).Select(entry => entry.Key))
            .Distinct()
            .ToList();

        var (creditRows, cupResultRows) =
            await FetchBowlerStatsAsync(legacyBowlerIds, seasonStart, seasonEndExclusive);

        var unmappedBowlers = new Dictionary<BowlerId, int>();

        BowlerId Bowler(int legacyId)
        {
            if (!bowlerIdByLegacyId.TryGetValue(legacyId, out var id))
            {
                id = BowlerId.New();
                bowlerIdByLegacyId.Add(legacyId, id);
                unmappedBowlers.Add(id, legacyId);
            }

            return id;
        }

        return new SoftwareStats(
            [.. qualifyingStats.Select(q => new QualifyingRow(
                Bowler(q.BowlerId), tournamentIdByLegacyId[q.TournamentId], q.Score, q.Games, q.HighGame))],
            [.. matchPlayStats.Select(m => new SoftwareMatchPlayRow(
                new MatchPlayRow(
                    Bowler(m.BowlerId), tournamentIdByLegacyId[m.TournamentId], m.Score, m.Games, m.HighGame, m.Winner),
                m.Round == RoundRobinRound))],
            [.. creditRows.Select(c => new CreditRow(Bowler(c.BowlerId), c.Amount))],
            [.. cupResultRows.Select(c => new CupResultRow(Bowler(c.BowlerId), c.Payout, DateOnly.FromDateTime(c.CupEnd)))],
            unmappedBowlers);
    }

    // Placeholders are numbered and bound individually (Id0, Id1, ...) rather than relying on
    // Dapper's automatic "IN @Ids" list expansion - see HallOfFame.cs's NewHallOfFameInductionSyncJob
    // for the full rationale: Dapper detects when the provider natively supports array parameters
    // (Npgsql does, the real neba-fwk SQL Server provider does not) and binds the whole collection as
    // a single native array parameter when it can, making "IN @Ids" provider-dependent - a syntax
    // error against the Postgres connection this test suite uses as a neba-fwk stand-in.
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S2077:Use a parameterized query instead of string formatting.",
        Justification = "The interpolated segment is only generated placeholder names (@Id0, @Id1, ...), never a data value - every id value itself is bound as a real DynamicParameters entry, not concatenated into the SQL text.")]
    private static (DynamicParameters Parameters, string Placeholders) BuildInClauseParameters(string parameterPrefix, List<int> values)
    {
        var parameters = new DynamicParameters();
        var placeholders = new string[values.Count];
        for (var i = 0; i < values.Count; i++)
        {
            var name = $"{parameterPrefix}{i}";
            parameters.Add(name, values[i]);
            placeholders[i] = "@" + name;
        }

        return (parameters, string.Join(",", placeholders));
    }

    // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S2077:Use a parameterized query instead of string formatting.",
        Justification = "The interpolated segments below are only generated placeholder names (@TournamentId0, ...) from BuildInClauseParameters, never a data value - every id value itself is bound as a real DynamicParameters entry, not concatenated into the SQL text.")]
    private async Task<(List<LegacyQualifyingStatsRow> Qualifying, List<LegacyMatchPlayStatsRow> MatchPlay)>
        FetchTournamentStatsAsync(List<int> tournamentIds)
    {
        if (tournamentIds.Count == 0)
        {
            return ([], []);
        }

        var (parameters, placeholders) = BuildInClauseParameters("TournamentId", tournamentIds);

        var qualifyingStats = (await legacyConnection.QueryAsync<LegacyQualifyingStatsRow>(
            $"""
            SELECT
                s.BowlerId,
                s.TournamentId,
                q.SquadId,
                q.Score,
                q.Games,
                q.HighGame
            FROM
                Stats s
            INNER JOIN Stats_QualifyingStats q ON s.Id = q.Id
            WHERE
                s.TournamentId IN ({placeholders})
            """,
            parameters)).ToList();

        var matchPlayStats = (await legacyConnection.QueryAsync<LegacyMatchPlayStatsRow>(
            $"""
            SELECT
                s.BowlerId,
                s.TournamentId,
                m.Score,
                m.Games,
                m.HighGame,
                m.Winner,
                m.Round
            FROM
                Stats s
            INNER JOIN Stats_MatchPlayStats m ON s.Id = m.Id
            WHERE
                s.TournamentId IN ({placeholders})
            """,
            parameters)).ToList();

        return (qualifyingStats, matchPlayStats);
    }
#pragma warning restore DAP005

#pragma warning disable DAP005
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S2077:Use a parameterized query instead of string formatting.",
        Justification = "The interpolated segments below are only generated placeholder names (@BowlerId0, ...) from BuildInClauseParameters, never a data value - every id value itself is bound as a real DynamicParameters entry, not concatenated into the SQL text.")]
    private async Task<(List<LegacyCreditRow> Credits, List<LegacyCupResultRow> CupResults)>
        FetchBowlerStatsAsync(List<int> legacyBowlerIds, DateTime seasonStart, DateTime seasonEndExclusive)
    {
        if (legacyBowlerIds.Count == 0)
        {
            return ([], []);
        }

        var (parameters, placeholders) = BuildInClauseParameters("BowlerId", legacyBowlerIds);

        (DynamicParameters dynamicParameters, string s) = BuildInClauseParameters("BowlerId", legacyBowlerIds);
        dynamicParameters.Add("SeasonStart", seasonStart);
        dynamicParameters.Add("SeasonEndExclusive", seasonEndExclusive);
        var creditRows = (await legacyConnection.QueryAsync<LegacyCreditRow>(
            $"""
            SELECT
                bc.BowlerId,
                c.Amount
            FROM
                Credits c
            INNER JOIN Credits_BowlerCredit bc ON c.Id = bc.Id
            WHERE
                bc.BowlerId IN ({s}) AND bc.Taxable = 1
                AND c.IssuedDate >= @SeasonStart AND c.IssuedDate < @SeasonEndExclusive
            """,
            dynamicParameters)).ToList();

        var cupResultRows = (await legacyConnection.QueryAsync<LegacyCupResultRow>(
            $"""
            SELECT
                cr.BowlerId,
                cr.Payout,
                cu.[End] AS CupEnd
            FROM
                CupResults cr
            INNER JOIN Cups cu ON cr.CupId = cu.Id
            WHERE
                cr.BowlerId IN ({placeholders})
            """,
            parameters)).ToList();

        return (creditRows, cupResultRows);
    }
#pragma warning restore DAP005
}