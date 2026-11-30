using System.Data;
using System.Globalization;

using Dapper;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Legacy.Tournaments;

#pragma warning disable S1135 // The stop-gap must stay visible until it is removed.
// TODO: temporary. Once match play records are in the website, make the Placement Round calculation use them and delete
// this class and its legacy queries. See docs/plans/series-points-list.md#match-play-stop-gap.
//
// Tournaments and bowlers match on legacy ids only, never on names.
internal sealed class LegacyPlacementPlaySource(
    AppDbContext appDbContext,
    IDbConnection legacyConnection,
    ILogger<LegacyPlacementPlaySource> logger)
    : IPlacementPlaySource
{
    // The Software's round codes where the code is the number of bowlers left. Masters (double elimination) and
    // Invitational (round robin) use other codes, which say nothing about how far a bowler got.
    private static readonly HashSet<int> EliminationRounds = [64, 56, 48, 40, 32, 24, 16, 12, 8, 6, 4, 2];
#pragma warning restore S1135

    // The read runs under the Series' lock, so it gives up before a waiting admin write does (10 seconds).
    private static readonly TimeSpan ReadTimeLimit = TimeSpan.FromSeconds(5);

    public async Task<PlacementPlay> ReadAsync(
        TournamentId tournamentId, IReadOnlyCollection<BowlerId> field, CancellationToken cancellationToken)
    {
        var legacyId = await appDbContext.Tournaments.AsNoTracking()
            .Where(tournament => tournament.Id == tournamentId)
            .Select(tournament => tournament.LegacyId)
            .SingleOrDefaultAsync(cancellationToken);

        if (legacyId is not { } legacyTournamentId)
        {
            return Unavailable(tournamentId, "The tournament is not linked to the Software.");
        }

        LegacyRows rows;
#pragma warning disable CA1031 // Any failure to read must reach the caller as "unreadable", never as "no match play".
        try
        {
            using var limited = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limited.CancelAfter(ReadTimeLimit);
            rows = await ReadLegacyAsync(legacyTournamentId, limited.Token);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogLegacyPlacementPlayReadFailed(exception, tournamentId);
            return PlacementPlay.Unavailable("The Software's database could not be read. Try again later.");
        }
#pragma warning restore CA1031

        if (!rows.TournamentExists)
        {
            return Unavailable(tournamentId, "The tournament was not found in the Software.");
        }

        var unsupported = rows.Matches.Select(match => match.Round).Where(round => !EliminationRounds.Contains(round))
            .Distinct().Order().ToList();
        if (unsupported.Count > 0)
        {
            var rounds = string.Join(", ", unsupported.Select(round => round.ToString(CultureInfo.InvariantCulture)));
            return Unavailable(tournamentId, $"Its finals format is not supported (round {rounds}).");
        }

        var legacyBowlerIds = rows.Matches.Select(match => match.BowlerId)
            .Concat(rows.Blocks.Select(block => block.BowlerId))
            .Distinct()
            .ToList();
        var bowlerIds = await appDbContext.Bowlers.AsNoTracking()
            .Where(bowler => bowler.LegacyId != null && legacyBowlerIds.Contains(bowler.LegacyId.Value))
            .ToDictionaryAsync(bowler => bowler.LegacyId!.Value, bowler => bowler.Id, cancellationToken);

        // A match play row for nobody on the website could belong to a field bowler who has no legacy id.
        if (rows.Matches.Exists(match => !bowlerIds.ContainsKey(match.BowlerId)))
        {
            var unlinked = await appDbContext.Bowlers.AsNoTracking()
                .Where(bowler => field.Contains(bowler.Id) && bowler.LegacyId == null)
                .Select(bowler => bowler.Name.FirstName + " " + bowler.Name.LastName)
                .ToListAsync(cancellationToken);
            if (unlinked.Count > 0)
            {
                return Unavailable(tournamentId, $"Not linked to the Software: {string.Join(", ", unlinked.Order())}.");
            }
        }

        return new PlacementPlay
        {
            MatchPlay = rows.Matches
                .Where(match => bowlerIds.ContainsKey(match.BowlerId))
                .GroupBy(match => bowlerIds[match.BowlerId])
                .ToDictionary(group => group.Key, Finish),
            Blocks = rows.Blocks
                .Where(block => block.Games > 0 && bowlerIds.ContainsKey(block.BowlerId))
                .GroupBy(block => bowlerIds[block.BowlerId])
                .ToDictionary(
                    group => group.Key,
                    group => group.OrderByDescending(b => b.Score).ThenByDescending(b => b.HighGame)
                        .Select(b => new QualifyingBlock(b.Score, b.HighGame))
                        .First()),
        };
    }

    // Out in the furthest round lost. No loss means champion, who carries the score of the last match.
    private static MatchPlayFinish Finish(IEnumerable<MatchRow> matches)
    {
        var furthestFirst = matches.OrderBy(match => match.Round).ToList();
        var lost = furthestFirst.Find(match => !match.Winner);

        return lost is null
            ? new MatchPlayFinish(MatchPlayFinish.ChampionRound, furthestFirst[0].Score)
            : new MatchPlayFinish(lost.Round, lost.Score);
    }

    private PlacementPlay Unavailable(TournamentId tournamentId, string problem)
    {
        logger.LogLegacyPlacementPlayUnavailable(tournamentId);
        return PlacementPlay.Unavailable(problem);
    }

    private async Task<LegacyRows> ReadLegacyAsync(int legacyTournamentId, CancellationToken cancellationToken)
    {
        var parameters = new { TournamentId = legacyTournamentId };

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        // An unknown tournament would otherwise look the same as one with no match play.
        var tournaments = await legacyConnection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM Tournaments WHERE Id = @TournamentId",
            parameters, cancellationToken: cancellationToken));

        var matches = await legacyConnection.QueryAsync<MatchRow>(new CommandDefinition(
            """
            SELECT s.BowlerId, m.Round, m.Score, m.Winner
            FROM Stats s
            INNER JOIN Stats_MatchPlayStats m ON s.Id = m.Id
            WHERE s.TournamentId = @TournamentId
            """,
            parameters, cancellationToken: cancellationToken));

        var blocks = await legacyConnection.QueryAsync<BlockRow>(new CommandDefinition(
            """
            SELECT s.BowlerId, q.Score, q.Games, q.HighGame
            FROM Stats s
            INNER JOIN Stats_QualifyingStats q ON s.Id = q.Id
            WHERE s.TournamentId = @TournamentId
            """,
            parameters, cancellationToken: cancellationToken));
#pragma warning restore DAP005

        return new LegacyRows(tournaments > 0, [.. matches], [.. blocks]);
    }

    private sealed record LegacyRows(bool TournamentExists, List<MatchRow> Matches, List<BlockRow> Blocks);

    // Properties, not constructor parameters, so Dapper converts whatever integer width the columns have.
    // Dapper sets these through reflection, so the analyzer sees no writes. The setters are needed.
#pragma warning disable S1144 // Dapper fills these row properties by reflection.
    private sealed class MatchRow
    {
        public int BowlerId { get; init; }
        public int Round { get; init; }
        public int? Score { get; init; } // Baker finals record only who won
        public bool Winner { get; init; }
    }

    private sealed class BlockRow
    {
        public int BowlerId { get; init; }
        public int Score { get; init; }
        public int Games { get; init; }
        public int HighGame { get; init; }
    }
#pragma warning restore S1144
}

internal static partial class LegacyPlacementPlayLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Match play for tournament {TournamentId} could not be read from the Software's database.")]
    public static partial void LogLegacyPlacementPlayReadFailed(
        this ILogger<LegacyPlacementPlaySource> logger, Exception exception, TournamentId tournamentId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Match play for tournament {TournamentId} is unavailable from the Software's data.")]
    public static partial void LogLegacyPlacementPlayUnavailable(
        this ILogger<LegacyPlacementPlaySource> logger, TournamentId tournamentId);
}