using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;

namespace Neba.Api.Features.Tournaments;

/// <summary>A tournament's match play, ready to print.</summary>
/// <remarks>Carries no forfeit reason, since what prints is built from it.</remarks>
internal sealed class FinalsMatchPlayReader(AppDbContext appDbContext)
{
    public async Task<FinalsMatchPlay> ReadAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var finalists = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == id)
            .SelectMany(t => t.Finalists)
            .Select(f => new { f.Id, f.BowlerId, f.Seed, f.Bowler.Name })
            .ToListAsync(cancellationToken);

        var matches = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == id)
            .SelectMany(t => t.Matches)
            .Select(m => new
            {
                m.Round,
                m.MatchNumber,
                m.AdvancingCount,
                Competitors = m.Competitors.OrderBy(c => c.TournamentFinalistId).Select(c => new
                {
                    c.TournamentFinalistId,
                    c.Won,
                    c.Forfeited,
                    c.TieBreakerScore,
                    Games = c.Scores.OrderBy(s => s.GameNumber).Select(s => s.Score).ToList()
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        var bowlers = finalists.ToDictionary(f => f.Id, f => f.BowlerId.Value);

        return FinalsMatchPlay.Create(
            [.. finalists.Select(f => new FinalsMatchPlayFinalist(f.BowlerId.Value, f.Name, f.Seed))],
            [
                .. matches
                    .OrderByDescending(m => m.Round)
                    .ThenBy(m => m.MatchNumber)
                    .Select(m => new FinalsMatch(
                        m.Round,
                        m.MatchNumber,
                        m.AdvancingCount,
                        [
                            .. m.Competitors.Select(c => new FinalsMatchCompetitor(
                                bowlers[c.TournamentFinalistId], c.Won, c.Forfeited, c.Games, c.TieBreakerScore))
                        ]))
            ]);
    }
}