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
    IDbConnection legacyConnection,
    ILogger<LegacyStatsSource> logger)
    : ISoftwareStatsSource
{
    // The Software's code for a round robin match.
    private const int RoundRobinRound = 999;

    public async Task<SoftwareStats> ReadAsync(Season season, IReadOnlyCollection<BowlerId> websiteBowlers, CancellationToken ct)
    {
        // Half-open interval: Season.StartDate/EndDate are DateOnly, legacy Tournaments.Start/End are datetime.
        var seasonStart = season.StartDate.ToDateTime(TimeOnly.MinValue);
        var seasonEndExclusive = season.EndDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var seasonTournaments = await FetchSeasonTournamentsAsync(seasonStart, seasonEndExclusive);
        var (qualifyingStats, matchPlayStats, sideCutRows) =
            await FetchTournamentStatsAsync(seasonTournaments.ConvertAll(t => t.TournamentId));

        var tournamentIdByLegacyId = await db.Tournaments
            .Where(tournament => tournament.LegacyId != null)
            .Select(tournament => new { LegacyId = tournament.LegacyId!.Value, tournament.Id })
            .ToDictionaryAsync(tournament => tournament.LegacyId, tournament => tournament.Id, ct);
        var bowlerIdByLegacyId = await db.Bowlers
            .Where(bowler => bowler.LegacyId != null)
            .Select(bowler => new { LegacyId = bowler.LegacyId!.Value, bowler.Id })
            .ToDictionaryAsync(bowler => bowler.LegacyId, bowler => bowler.Id, ct);
        var linkedBowlers = bowlerIdByLegacyId.Values.ToHashSet();

        var websiteBowlerIds = websiteBowlers.ToHashSet();
        var legacyBowlerIds = qualifyingStats.Select(q => q.BowlerId)
            .Concat(matchPlayStats.Select(m => m.BowlerId))
            .Concat(bowlerIdByLegacyId.Where(entry => websiteBowlerIds.Contains(entry.Value)).Select(entry => entry.Key))
            .Distinct()
            .ToList();

        var (bowlerRows, creditRows, cupResultRows) =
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

        TournamentId Tournament(int legacyId)
        {
            if (!tournamentIdByLegacyId.TryGetValue(legacyId, out var id))
            {
                id = TournamentId.New();
                tournamentIdByLegacyId.Add(legacyId, id);
            }

            return id;
        }

        return new SoftwareStats(
            [.. seasonTournaments.Select(t => new SeasonTournament(
                Tournament(t.TournamentId), DateOnly.FromDateTime(t.Start), DateOnly.FromDateTime(t.End),
                t.YearlyStatEligible, ToTournamentType(t.SinglesTournamentType)))],
            [.. qualifyingStats.Select(q => new QualifyingRow(
                Bowler(q.BowlerId), Tournament(q.TournamentId), q.Score, q.Games, q.HighGame))],
            [.. matchPlayStats.Select(m => new SoftwareMatchPlayRow(
                new MatchPlayRow(Bowler(m.BowlerId), Tournament(m.TournamentId), m.Score, m.Games, m.HighGame, m.Winner),
                m.Round == RoundRobinRound))],
            SideCuts(sideCutRows, Bowler, Tournament),
            [.. bowlerRows.Select(b => new BowlerFacts(
                Bowler(b.BowlerId), b.Gender == 1,
                b.DateOfBirth is { } dateOfBirth ? DateOnly.FromDateTime(dateOfBirth) : null))],
            [.. creditRows.Select(c => new CreditRow(Bowler(c.BowlerId), c.Amount))],
            [.. cupResultRows.Select(c => new CupResultRow(Bowler(c.BowlerId), c.Payout, DateOnly.FromDateTime(c.CupEnd)))],
            unmappedBowlers,
            linkedBowlers,
            sideCutRows.Count(r => r.SideCut is not null));
    }

    // SinglesTournamentTypes int values (BOM/NEBA.BOM/Tournaments/Singles/SinglesTournamentTypes.cs).
    private static TournamentType? ToTournamentType(int? singlesTournamentType)
        => singlesTournamentType switch
        {
            1 => TournamentType.NonChampions,
            2 => TournamentType.Senior,
            3 => TournamentType.Women,
            4 => TournamentType.TournamentOfChampions,
            7 => TournamentType.Youth,
            8 => TournamentType.SeniorAndWomen,
            _ => null,
        };

    // Stats_ResultsStats is only ever meant to hold one row per (BowlerId, TournamentId), but
    // that's convention, not a schema constraint - same caveat SyncTournamentResultsJob already
    // defends against for the Place/Payout/Points read. An anomalous duplicate here would crash
    // an unguarded ToDictionary, so log and skip it instead of failing the whole season regenerate.
    private Dictionary<(BowlerId, TournamentId), int?> SideCuts(
        List<LegacySideCutRow> sideCutRows, Func<int, BowlerId> bowler, Func<int, TournamentId> tournament)
    {
        var rowsByKey = sideCutRows.GroupBy(r => (r.BowlerId, r.TournamentId)).ToList();
        foreach (var anomalyKey in rowsByKey.Where(g => g.Count() > 1).Select(g => g.Key))
        {
            logger.LogLegacyBowlerHasMultipleSideCutRows(anomalyKey.BowlerId, anomalyKey.TournamentId);
        }

        return rowsByKey
            .Where(g => g.Count() == 1)
            .ToDictionary(g => (bowler(g.Key.BowlerId), tournament(g.Key.TournamentId)), g => g.Single().SideCut);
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
    private async Task<List<LegacySeasonTournamentRow>> FetchSeasonTournamentsAsync(DateTime seasonStart, DateTime seasonEndExclusive)
        => [.. (await legacyConnection.QueryAsync<LegacySeasonTournamentRow>(
            """
            SELECT
                t.Id AS TournamentId,
                t.Start,
                t.[End],
                t.YearlyStatEligible,
                st.TournamentType AS SinglesTournamentType
            FROM
                Tournaments t
            LEFT JOIN Tournaments_SinglesTournament st ON st.Id = t.Id
            WHERE
                t.Start >= @SeasonStart AND t.[End] < @SeasonEndExclusive
            """,
            new { SeasonStart = seasonStart, SeasonEndExclusive = seasonEndExclusive }))];

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S2077:Use a parameterized query instead of string formatting.",
        Justification = "The interpolated segments below are only generated placeholder names (@TournamentId0, ...) from BuildInClauseParameters, never a data value - every id value itself is bound as a real DynamicParameters entry, not concatenated into the SQL text.")]
    private async Task<(List<LegacyQualifyingStatsRow> Qualifying, List<LegacyMatchPlayStatsRow> MatchPlay, List<LegacySideCutRow> SideCuts)>
        FetchTournamentStatsAsync(List<int> tournamentIds)
    {
        if (tournamentIds.Count == 0)
        {
            return ([], [], []);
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

        var sideCutRows = (await legacyConnection.QueryAsync<LegacySideCutRow>(
            $"""
            SELECT
                s.BowlerId,
                s.TournamentId,
                r.SideCut
            FROM
                Stats s
            INNER JOIN Stats_ResultsStats r ON s.Id = r.Id
            WHERE
                s.TournamentId IN ({placeholders})
            """,
            parameters)).ToList();

        return (qualifyingStats, matchPlayStats, sideCutRows);
    }
#pragma warning restore DAP005

#pragma warning disable DAP005
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S2077:Use a parameterized query instead of string formatting.",
        Justification = "The interpolated segments below are only generated placeholder names (@BowlerId0, ...) from BuildInClauseParameters, never a data value - every id value itself is bound as a real DynamicParameters entry, not concatenated into the SQL text.")]
    private async Task<(List<LegacyBowlerRow> Bowlers, List<LegacyCreditRow> Credits, List<LegacyCupResultRow> CupResults)>
        FetchBowlerStatsAsync(List<int> legacyBowlerIds, DateTime seasonStart, DateTime seasonEndExclusive)
    {
        if (legacyBowlerIds.Count == 0)
        {
            return ([], [], []);
        }

        var (parameters, placeholders) = BuildInClauseParameters("BowlerId", legacyBowlerIds);

        var bowlerRows = (await legacyConnection.QueryAsync<LegacyBowlerRow>(
            $"""
            SELECT
                Id AS BowlerId,
                Gender,
                DateOfBirth
            FROM
                Bowlers
            WHERE
                Id IN ({placeholders})
            """,
            parameters)).ToList();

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

        return (bowlerRows, creditRows, cupResultRows);
    }
#pragma warning restore DAP005
}