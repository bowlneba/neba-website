using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series;

/// <summary>Reads the Placement Round's match play and qualifying blocks from the website's own records.</summary>
internal sealed class WebsitePlacementPlaySource(AppDbContext appDbContext) : IPlacementPlaySource
{
    // Rounds whose number is the count of bowlers left. Other formats say nothing about how far a bowler got.
    private static readonly HashSet<int> EliminationRounds = [64, 56, 48, 40, 32, 24, 16, 12, 8, 6, 4, 2];

    public async Task<PlacementPlay> ReadAsync(
        TournamentId tournamentId, IReadOnlyCollection<BowlerId> field, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments.AsNoTracking()
            .Include(t => t.Squads)
            .Include(t => t.Finalists)
            .Include(t => t.Matches).ThenInclude(m => m.Competitors).ThenInclude(c => c.Scores)
            .AsSplitQuery()
            .SingleAsync(t => t.Id == tournamentId, cancellationToken);

        if (tournament.Matches.Count == 0)
        {
            return PlacementPlay.Unavailable("Match play has not reached the website.");
        }

        if (tournament.Matches.Any(m => m.BracketSide is not null || !EliminationRounds.Contains(m.Round)))
        {
            return PlacementPlay.Unavailable("Its finals format is not supported.");
        }

        var bowlerByFinalist = tournament.Finalists.ToDictionary(f => f.Id, f => f.BowlerId);
        var finishes = tournament.Matches
            .SelectMany(m => m.Competitors, (m, c) => (
                Bowler: bowlerByFinalist[c.TournamentFinalistId],
                m.Round,
                c.Won,
                Score: c.Scores.Count == 0 ? (int?)null : c.Scores.Sum(s => s.Score)))
            .GroupBy(x => x.Bowler)
            .ToDictionary(g => g.Key, g =>
            {
                // Out in the furthest round lost. No loss means champion, with the last match's score.
                var furthestFirst = g.OrderBy(x => x.Round).ToList();
                var lost = furthestFirst.FindIndex(x => !x.Won);
                return lost < 0
                    ? new MatchPlayFinish(MatchPlayFinish.ChampionRound, furthestFirst[0].Score)
                    : new MatchPlayFinish(furthestFirst[lost].Round, furthestFirst[lost].Score);
            });

        // Anyone with no loss reads as champion, so a missing final would give two.
        if (finishes.Values.Count(f => f.Round == MatchPlayFinish.ChampionRound) != 1)
        {
            return PlacementPlay.Unavailable("Match play is not finished on the website.");
        }

        var squadIds = tournament.Squads.Select(s => s.Id).ToList();
        var blocks = await appDbContext.SquadScores.AsNoTracking()
            .Where(s => squadIds.Contains(s.SquadId))
            .GroupBy(s => new { s.SquadId, s.BowlerId })
            .Select(g => new { g.Key.BowlerId, Total = g.Sum(s => s.Score), HighGame = g.Max(s => s.Score) })
            .ToListAsync(cancellationToken);

        return !finishes.Keys.All(bowler => blocks.Exists(b => b.BowlerId == bowler))
            ? PlacementPlay.Unavailable("Squad scores have not reached the website.")
            : new PlacementPlay
            {
                MatchPlay = finishes,
                Blocks = blocks.GroupBy(b => b.BowlerId).ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(b => b.Total).ThenByDescending(b => b.HighGame)
                        .Select(b => new QualifyingBlock(b.Total, b.HighGame))
                        .First()),
            };
    }
}