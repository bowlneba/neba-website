using System.Collections.Frozen;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.ServiceDefaults.Time;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Features.Series;

internal sealed class SeriesAdvancementFactsReader(AppDbContext appDbContext, IPlacementPlaySource placementPlaySource)
    : ISeriesAdvancementFactsReader
{
    public Task<AdvancementFacts> ReadAsync(SeriesAggregate series, CancellationToken cancellationToken)
        => ReadCoreAsync(series, [], cancellationToken);

    public Task<AdvancementFacts> ReadAsync(SeriesAggregate series, BowlerId joining, CancellationToken cancellationToken)
        => ReadCoreAsync(series, [joining], cancellationToken);

    private async Task<AdvancementFacts> ReadCoreAsync(
        SeriesAggregate series, BowlerId[] joining, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(series);

        var stages = series.Stages.OrderBy(stage => stage.Order).ToList();
        var tournamentIds = stages.Select(stage => stage.TournamentId).Distinct().ToList();

        var tournamentRows = await appDbContext.Tournaments.AsNoTracking()
            .Where(tournament => tournamentIds.Contains(tournament.Id))
            .Select(tournament => new { tournament.Id, tournament.Status, tournament.StartDate, tournament.EndDate })
            .ToDictionaryAsync(tournament => tournament.Id, cancellationToken);

        var finalizedIds = tournamentRows.Values
            .Where(row => row.Status == TournamentStatus.Completed || row.Status == TournamentStatus.Truncated)
            .Select(row => row.Id)
            .ToList();

        var survivorTournamentIds = stages
            .Where(stage => stage.Kind == StageKind.Survivor && tournamentRows.ContainsKey(stage.TournamentId))
            .Select(stage => stage.TournamentId)
            .Distinct()
            .ToList();

        // One query each for results, squads and scores, however many Stages the Series has.
        var resultsByTournament = await StageResultRowsReader.ReadForTournamentsAsync(appDbContext, finalizedIds, cancellationToken);
        var historicalByTournament = (await StageResultRowsReader.ReadHistoricalAsync(
                appDbContext, [.. finalizedIds.Where(id => !resultsByTournament.Contains(id))], cancellationToken))
            .ToLookup(result => result.TournamentId, result => new StageResultRow(result.BowlerId, result.Place));
        var squadsByTournament = await ReadSquadsAsync(survivorTournamentIds, cancellationToken);

        var tournaments = new Dictionary<TournamentId, StageTournamentResults>();
        foreach (var stage in stages)
        {
            if (tournaments.ContainsKey(stage.TournamentId) || !tournamentRows.TryGetValue(stage.TournamentId, out var row))
            {
                continue;
            }

            tournaments[stage.TournamentId] = new StageTournamentResults
            {
                TournamentId = stage.TournamentId,
                Status = row.Status,
                StartDate = row.StartDate,
                EndDate = row.EndDate,
                Results = historicalByTournament.Contains(stage.TournamentId)
                    ? [.. historicalByTournament[stage.TournamentId].OrderBy(result => result.Place)]
                    : [.. resultsByTournament[stage.TournamentId]],
                Squads = stage.Kind == StageKind.Survivor
                    ? squadsByTournament.GetValueOrDefault(stage.TournamentId) ?? []
                    : [],
            };
        }

        var backfill = await ReadBackfillAsync(series, tournaments, cancellationToken);

        var qualifyingDates = stages
            .Where(stage => stage.Kind == StageKind.Qualifying)
            .Select(stage => tournaments.GetValueOrDefault(stage.TournamentId))
            .OfType<StageTournamentResults>()
            .Select(result => result.EndDate)
            .Concat(backfill is null ? [] : [backfill.AsOf])
            .Distinct()
            .ToList();

        var membersOnDate = await MembersOnDateReader.ReadForDatesAsync(appDbContext, qualifyingDates, cancellationToken);

        var sortNames = await ReadSortNamesAsync(series, tournaments.Values, backfill, joining, cancellationToken);

        var placement = await ReadPlacementPlayAsync(series, tournaments, cancellationToken);

        return new AdvancementFacts
        {
            Placement = placement,
            Tournaments = tournaments,
            MembersOnDate = membersOnDate,
            Backfill = backfill,
            SortNames = sortNames,
        };
    }

    // Read only when the Placement Stage could be calculated, so an unreachable source blocks nothing earlier.
    private async Task<PlacementPlay> ReadPlacementPlayAsync(
        SeriesAggregate series,
        Dictionary<TournamentId, StageTournamentResults> tournaments,
        CancellationToken cancellationToken)
    {
        var stage = series.Stages.FirstOrDefault(s => s.Kind == StageKind.Placement);
        if (stage is null || !tournaments.TryGetValue(stage.TournamentId, out var tournament) || tournament.Results.Count == 0)
        {
            return PlacementPlay.None;
        }

        var play = await placementPlaySource.ReadAsync(
            stage.TournamentId, [.. series.FieldEntries.Select(entry => entry.BowlerId)], cancellationToken);
        if (play.Problem is not null)
        {
            return play;
        }

        // The website's own squad scores win; pre-2026 tournaments have none.
        var blocks = await ReadBlocksAsync(stage.TournamentId, cancellationToken);

        return blocks.Count == 0 ? play : play with { Blocks = blocks };
    }

    private async Task<Dictionary<BowlerId, QualifyingBlock>> ReadBlocksAsync(
        TournamentId tournamentId, CancellationToken cancellationToken)
    {
        var squads = await StageSquadsReader.ReadForTournamentsAsync(appDbContext, [tournamentId], cancellationToken);
        var squadIds = squads[tournamentId].Select(squad => squad.SquadId).ToList();

        var blocks = await appDbContext.SquadScores.AsNoTracking()
            .Where(score => squadIds.Contains(score.SquadId))
            .GroupBy(score => new { score.SquadId, score.BowlerId })
            .Select(group => new { group.Key.BowlerId, Total = group.Sum(score => score.Score), HighGame = group.Max(score => score.Score) })
            .ToListAsync(cancellationToken);

        return blocks
            .GroupBy(block => block.BowlerId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(b => b.Total).ThenByDescending(b => b.HighGame)
                    .Select(b => new QualifyingBlock(b.Total, b.HighGame))
                    .First());
    }

    private async Task<Dictionary<TournamentId, IReadOnlyList<StageSquadFact>>> ReadSquadsAsync(
        IReadOnlyCollection<TournamentId> tournamentIds, CancellationToken cancellationToken)
    {
        var squadsByTournament = await StageSquadsReader.ReadForTournamentsAsync(appDbContext, tournamentIds, cancellationToken);

        var squadIds = tournamentIds.SelectMany(id => squadsByTournament[id]).Select(squad => squad.SquadId).ToList();
        if (squadIds.Count == 0)
        {
            return [];
        }

        var totals = (await appDbContext.SquadScores.AsNoTracking()
            .Where(score => squadIds.Contains(score.SquadId))
            .GroupBy(score => new { score.SquadId, score.BowlerId })
            .Select(group => new { group.Key.SquadId, group.Key.BowlerId, Total = group.Sum(score => score.Score), Games = group.Count() })
            .ToListAsync(cancellationToken))
            .ToLookup(total => total.SquadId);

        return tournamentIds.ToDictionary(
            id => id,
            id => (IReadOnlyList<StageSquadFact>)[.. squadsByTournament[id].Select(squad =>
            {
                // Squad times are stored in UTC; the Series designation compares Eastern wall-clock time.
                var (date, time) = NebaTime.DateAndTimeOf(squad.BowlingDateTimeUtc);

                return new StageSquadFact(
                    squad.SquadId,
                    date,
                    time,
                    [.. totals[squad.SquadId].Select(total => new SquadBowlerTotal(total.BowlerId, total.Total, total.Games))]);
            })]);
    }

    private async Task<BackfillFacts?> ReadBackfillAsync(
        SeriesAggregate series,
        Dictionary<TournamentId, StageTournamentResults> tournaments,
        CancellationToken cancellationToken)
    {
        var lastQualifying = series.LastQualifyingStage;
        if (lastQualifying is null || !tournaments.ContainsKey(lastQualifying.TournamentId))
        {
            return null;
        }

        // The chosen points tournament need not be one of the Stages.
        var pointsTournamentId = series.PointsListTournamentId ?? lastQualifying.TournamentId;
        var pointsTournament = await appDbContext.Tournaments.AsNoTracking()
            .Where(tournament => tournament.Id == pointsTournamentId)
            .Select(tournament => new
            {
                tournament.Name,
                tournament.SeasonId,
                tournament.StatsEligible,
                tournament.Status,
                tournament.StartDate,
                tournament.EndDate,
                HasResults = tournament.Results.Any(),
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (pointsTournament is null)
        {
            return null;
        }

        // Carried only for a chosen tournament, so the Series can tell when it stops being a valid choice.
        var chosen = series.PointsListTournamentId is null
            ? null
            : new StageTournamentFacts
            {
                TournamentId = pointsTournamentId,
                TournamentName = pointsTournament.Name,
                SeasonId = pointsTournament.SeasonId,
                StatsEligible = pointsTournament.StatsEligible,
                Status = pointsTournament.Status,
                StartDate = pointsTournament.StartDate,
                EndDate = pointsTournament.EndDate,
            };

        var finished = pointsTournament.Status == TournamentStatus.Completed
            || pointsTournament.Status == TournamentStatus.Truncated;

        var historical = finished && !pointsTournament.HasResults
            && await appDbContext.HistoricalTournamentResults.AsNoTracking()
                .AnyAsync(result => result.Tournament.Id == pointsTournamentId, cancellationToken);
        if (historical)
        {
            return new BackfillFacts(pointsTournament.EndDate, false, []) { IsHistorical = true, ChosenTournament = chosen };
        }

        var points = await OpenBowlerOfTheYearPointsReader.ReadAsync(
            appDbContext,
            series.SeasonId,
            pointsTournament.EndDate,
            [.. series.Stages.Where(stage => stage.Kind != StageKind.Qualifying).Select(stage => stage.TournamentId)],
            cancellationToken);

        return new BackfillFacts(
            pointsTournament.EndDate,
            finished && pointsTournament.HasResults && points.IsReady,
            [.. points.Points.Select(row => new BowlerPointsFact(row.BowlerId, row.Points))])
        {
            ChosenTournament = chosen,
        };
    }

    private async Task<IReadOnlyDictionary<BowlerId, BowlerSortName>> ReadSortNamesAsync(
        SeriesAggregate series,
        IEnumerable<StageTournamentResults> tournaments,
        BackfillFacts? backfill,
        BowlerId[] joining,
        CancellationToken cancellationToken)
    {
        var bowlerIds = tournaments.SelectMany(tournament => tournament.Results.Select(result => result.BowlerId))
            .Concat(backfill?.Points.Select(point => point.BowlerId) ?? [])
            .Concat(series.FieldEntries.Select(entry => entry.BowlerId))
            .Concat(series.PointsListOverrides.Select(pick => pick.BowlerId))
            .Concat(joining)
            .Distinct()
            .ToList();

        return bowlerIds.Count == 0
            ? FrozenDictionary<BowlerId, BowlerSortName>.Empty
            : await appDbContext.Bowlers.AsNoTracking()
                .Where(bowler => bowlerIds.Contains(bowler.Id))
                .Select(bowler => new { bowler.Id, bowler.Name.LastName, bowler.Name.FirstName })
                .ToDictionaryAsync(bowler => bowler.Id, bowler => new BowlerSortName(bowler.LastName, bowler.FirstName), cancellationToken);
    }
}