using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series;

internal sealed record StageResultPickRow(BowlerId BowlerId, Name BowlerName, int Place);

internal sealed record HistoricalStageResultRow(TournamentId TournamentId, BowlerId BowlerId, Name BowlerName, int Place);

internal static class StageResultRowsReader
{
    /// <summary>Null when the Series or Stage does not exist. Rows without a place (team results not yet grouped) are left out. An empty list means the tournament has no placed results yet.</summary>
    public static async Task<IReadOnlyList<StageResultPickRow>?> ReadAsync(
        AppDbContext appDbContext, SeriesId seriesId, SeriesStageId stageId, CancellationToken cancellationToken)
    {
        var stage = await appDbContext.Series.AsNoTracking()
            .Where(series => series.Id == seriesId)
            .SelectMany(series => series.Stages)
            .Where(s => s.Id == stageId)
            .Select(s => new { s.TournamentId })
            .SingleOrDefaultAsync(cancellationToken);

        if (stage is null)
        {
            return null;
        }

        // The pick list leaves out deceased bowlers; ReadForTournamentsAsync and ReadHistoricalAsync keep them for advancement.
        var rows = await appDbContext.Tournaments.AsNoTracking()
                .Where(tournament => tournament.Id == stage.TournamentId)
                .SelectMany(tournament => tournament.Results.Where(result => result.Place > 0 && !result.Bowler.IsDeceased))
                .OrderBy(result => result.Place)
                .ThenBy(result => result.Bowler.Name.LastName)
                .ThenBy(result => result.Bowler.Name.FirstName)
                .Select(result => new StageResultPickRow(result.BowlerId, result.Bowler.Name, result.Place))
                .ToListAsync(cancellationToken);

        // The AnyAsync "website has results" check stays unfiltered: if every website result were deceased, a filtered
        // check would wrongly fall back to history.
        if (rows.Count > 0 || await appDbContext.Tournaments.AsNoTracking()
                .AnyAsync(tournament => tournament.Id == stage.TournamentId && tournament.Results.Any(), cancellationToken))
        {
            return rows;
        }

        var historical = await appDbContext.HistoricalTournamentResults.AsNoTracking()
            .Where(result => result.Tournament.Id == stage.TournamentId && result.Place > 0 && !result.Bowler.IsDeceased)
            .Select(result => new { BowlerId = result.Bowler.Id, BowlerName = result.Bowler.Name, Place = result.Place!.Value })
            .ToListAsync(cancellationToken);

        return [.. historical
            .OrderBy(row => row.Place)
            .ThenBy(row => row.BowlerName.LastName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.BowlerName.FirstName, StringComparer.OrdinalIgnoreCase)
            .Select(row => new StageResultPickRow(row.BowlerId, row.BowlerName, row.Place))];
    }

    /// <summary>
    /// Pre-2026 results of the tournaments, for a caller that found no website results for them. A blank historical place
    /// reads as 0, which means no real place.
    /// </summary>
    public static async Task<IReadOnlyList<HistoricalStageResultRow>> ReadHistoricalAsync(
        AppDbContext appDbContext, IReadOnlyCollection<TournamentId> tournamentIds, CancellationToken cancellationToken)
        => tournamentIds.Count == 0
            ? []
            : await appDbContext.HistoricalTournamentResults.AsNoTracking()
                .Where(result => tournamentIds.Contains(result.Tournament.Id))
                .Select(result => new HistoricalStageResultRow(
                    result.Tournament.Id, result.Bowler.Id, result.Bowler.Name, result.Place ?? 0))
                .ToListAsync(cancellationToken);

    /// <summary>The place of every bowler in each of the tournaments, in one query. A tournament with no results has no entry.</summary>
    public static async Task<ILookup<TournamentId, StageResultRow>> ReadForTournamentsAsync(
        AppDbContext appDbContext, IReadOnlyCollection<TournamentId> tournamentIds, CancellationToken cancellationToken)
    {
        var rows = await appDbContext.Tournaments.AsNoTracking()
            .Where(tournament => tournamentIds.Contains(tournament.Id))
            .SelectMany(tournament => tournament.Results, (tournament, result) => new { TournamentId = tournament.Id, result.BowlerId, result.Place })
            .OrderBy(row => row.Place)
            .ToListAsync(cancellationToken);

        return rows.ToLookup(row => row.TournamentId, row => new StageResultRow(row.BowlerId, row.Place));
    }
}