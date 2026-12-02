using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.GetSeriesAdvancement;

internal sealed class GetSeriesAdvancementQueryHandler(
    AppDbContext appDbContext)
    : IQueryHandler<GetSeriesAdvancementQuery, ErrorOr<SeriesAdvancementDto>>
{
    public async Task<ErrorOr<SeriesAdvancementDto>> HandleAsync(
        GetSeriesAdvancementQuery query, CancellationToken cancellationToken)
    {
        var rows = await SeriesAdvancementReader.ReadAsync(appDbContext, query.SeriesId, cancellationToken);
        if (rows is null)
        {
            return SeriesErrors.NotFound(query.SeriesId);
        }

        var ordered = rows.Stages.OrderBy(s => s.Order).ToList();

        var stages = ordered.ConvertAll(stage => StageOf(stage, rows, ordered));

        var targetField = rows.Stages
            .Where(s => s.Kind == StageKind.Qualifying)
            .Sum(s => SeriesAdvancementRules.TargetSlots(s.SlotCount, s.AdvancingCount, s.TournamentType.TeamSize));

        return new SeriesAdvancementDto(rows.Header.Version, targetField, stages, PositionsOf(rows))
        {
            Finale = FinaleOf(rows),
            PointsList = PointsListOf(rows),
        };
    }

    private static StageAdvancementDto StageOf(
        AdvancementStageRow stage, SeriesAdvancementRows rows, List<AdvancementStageRow> ordered)
    {
        var entries = rows.FieldEntries
            .Where(e => e.SourceStageId == stage.StageId)
            .InFieldOrder(
                e => e.Place,
                e => e.BackfillPoints,
                e => e.BowlerName.LastName,
                e => e.BowlerName.FirstName,
                e => e.BowlerId.Value)
            .Select(e => new FieldEntryDto(
                e.BowlerId, e.BowlerName.ToDisplayName(), stage.StageId, e.Place, e.ViaOverride))
            .ToList();

        int? vacant = stage.SlotCount is { } slots
            ? SeriesAdvancementRules.Vacancies(slots, rows.FieldEntries.Count(e => e.SourceStageId == stage.StageId && !e.ViaOverride))
            : null;

        var alreadyAdvanced = rows.AlreadyAdvanced
            .Where(a => a.StageId == stage.StageId)
            .Select(a => new AlreadyAdvancedDto(
                a.BowlerId, a.BowlerName.ToDisplayName(), a.Place, a.EarlierStageId,
                rows.Stages.Single(s => s.StageId == a.EarlierStageId).Order))
            .OrderBy(a => a.Place)
            .ThenBy(a => a.BowlerName, StringComparer.Ordinal)
            .ThenBy(a => a.BowlerId.Value)
            .ToList();

        var overrides = rows.Overrides
            .Where(o => o.StageId == stage.StageId)
            .OrderBy(o => o.CreatedAt)
            .ThenBy(o => o.OverrideId.Value)
            .Select(o => new StageOverrideDto(
                o.OverrideId, o.BowlerId, o.BowlerName.ToDisplayName(), o.Kind.Name,
                o.Reason, o.CreatedBy, o.CreatedAt, o.Applied))
            .ToList();

        var outcomes = rows.SurvivorOutcomes
            .Where(o => o.StageId == stage.StageId)
            .Select(o => new SurvivorOutcomeDto(o.BowlerId, o.BowlerName.ToDisplayName(), o.BlockTotal, o.Advanced))
            .OrderByDescending(o => o.BlockTotal ?? int.MinValue)
            .ThenBy(o => o.BowlerName, StringComparer.Ordinal)
            .ThenBy(o => o.BowlerId.Value)
            .ToList();

        var firstUnofficialEarlier = SeriesAdvancementRules.FirstUnofficialEarlierOrder(
            ordered.Select(s => (s.Order, s.Status)), stage.Order);

        var canMakeOfficial = stage.Status != StageStatus.Official
            && SeriesAdvancementRules.MakeOfficialBlocker(
                stage.Status, stage.IsStale,
                awaitingPointsList: stage.Kind != StageKind.Qualifying && rows.Header.PointsListStatus != StageStatus.Official,
                firstUnofficialEarlier) is null;

        return new StageAdvancementDto(
            stage.StageId,
            stage.Order,
            stage.Kind.Name,
            stage.Status.Name,
            stage.IsStale,
            NeedsSquad: stage.Kind == StageKind.Survivor && (stage.SquadId is null || !stage.SquadExists),
            stage.ComputedAt,
            canMakeOfficial,
            stage.OfficialAt,
            stage.SlotCount,
            vacant,
            stage.TournamentId,
            stage.TournamentStatus.Name,
            stage.SquadId,
            entries,
            alreadyAdvanced,
            overrides,
            outcomes);
    }

    private static List<SeriesPositionDto> PositionsOf(SeriesAdvancementRows rows)
    {
        var finalistCount = rows.Header.FinalistCount;
        var prizes = rows.PrizeFund.ToDictionary(a => a.Position, a => a.Amount);
        var paid = rows.Payouts.ToDictionary(p => p.BowlerId, p => p.Amount); // one payout per bowler

        return [.. rows.Positions
            .OrderBy(p => p.Position)
            .ThenBy(p => p.BowlerId.Value)
            .Select(p => new SeriesPositionDto(p.BowlerId, p.BowlerName.ToDisplayName(), p.Position, p.Bowled, p.IsFinalist, p.TournamentPlace)
            {
                ComputedPosition = p.ComputedPosition,
                FinalePosition = p.FinalePosition,
                CanBeChosen = p.CanBeChosen,
                SettledBy = SeriesPayoutRules.SettledBy(p.Position, finalistCount).ToString(),
                PrizeAmount = prizes.TryGetValue(p.FinalePosition ?? p.Position, out var amount) ? amount : (decimal?)null,
                PaidAmount = paid.TryGetValue(p.BowlerId, out var paidAmount) ? paidAmount : (decimal?)null,
            })];
    }

    private static AdvancementFinaleDto? FinaleOf(SeriesAdvancementRows rows)
    {
        if (rows.Header.FinalistCount is not { } count)
        {
            return null;
        }

        var placement = rows.Stages.FirstOrDefault(s => s.Kind == StageKind.Placement);
        var placementOfficial = placement?.Status == StageStatus.Official;
        var finalists = rows.Positions.Where(p => p.IsFinalist == true).ToList();
        var officialAt = rows.Header.FinaleOfficialAt;

        return new AdvancementFinaleDto(
            count,
            officialAt,
            CanReplace: SeriesPayoutRules.CanReplaceFinalist(placementOfficial, officialAt is not null, finalists.Count, rows.Positions.Count),
            CanEnterOrder: SeriesPayoutRules.CanEnterFinaleOrder(placementOfficial, finalists.Count),
            CanMarkOfficial: officialAt is null
                && SeriesPayoutRules.MakeFinaleOfficialBlocker(
                    placementOfficial,
                    placement?.IsStale == true,
                    finalists.Count > 0 && finalists.TrueForAll(p => p.FinalePosition is not null)) is null);
    }

    private static AdvancementPointsListDto? PointsListOf(SeriesAdvancementRows rows)
    {
        if (rows.PointsTournament is not { } tournament)
        {
            return null;
        }

        var qualifying = rows.Stages.Where(s => s.Kind == StageKind.Qualifying).OrderBy(s => s.Order).ToList();
        var last = qualifying[^1];
        var header = rows.Header;

        var problem = header.PointsListIsChosen
            ? SeriesAdvancementRules.PointsTournamentProblem(
                header.SeasonId, tournament, last.TournamentId, LastQualifyingEnd(rows, last, tournament), rows.FinalsStartDate)
            : null;

        int? vacancies = qualifying.TrueForAll(s => s.SlotCount is not null)
            ? qualifying.Sum(s => SeriesAdvancementRules.Vacancies(
                s.SlotCount!.Value, rows.FieldEntries.Count(e => e.SourceStageId == s.StageId && !e.ViaOverride)))
            : null;

        return new AdvancementPointsListDto
        {
            TournamentId = tournament.TournamentId,
            TournamentName = tournament.TournamentName,
            TournamentEndDate = tournament.EndDate,
            IsChosenTournament = header.PointsListIsChosen,
            Status = header.PointsListStatus.Name,
            IsStale = header.PointsListIsStale,
            Problem = problem?.Description,
            AsOf = header.BackfillAsOf,
            VacancyCount = vacancies,
            ComputedAt = header.PointsListComputedAt,
            OfficialAt = header.PointsListOfficialAt,
            CanMakeOfficial = SeriesAdvancementRules.MakePointsListOfficialBlocker(
                header.PointsListStatus,
                header.PointsListIsStale,
                SeriesAdvancementRules.FirstUnofficialEarlierOrder(
                    rows.Stages.Select(s => (s.Order, s.Status)), last.Order + 1)) is null,
            Entries = [.. rows.FieldEntries
                .Where(e => e.SourceStageId is null)
                .InFieldOrder(
                    e => e.Place,
                    e => e.BackfillPoints,
                    e => e.BowlerName.LastName,
                    e => e.BowlerName.FirstName,
                    e => e.BowlerId.Value)
                .Select(e => new PointsListEntryDto(e.BowlerId, e.BowlerName.ToDisplayName(), e.BackfillPoints ?? 0))],
            Overrides = [.. rows.PointsOverrides
                .OrderBy(o => o.CreatedAt)
                .ThenBy(o => o.OverrideId.Value)
                .Select(o => new PointsListOverrideDto(
                    o.OverrideId, o.BowlerId, o.BowlerName.ToDisplayName(), o.Kind.Name, o.Points,
                    o.Reason, o.CreatedBy, o.CreatedAt, o.Applied))],
        };
    }

    private static DateOnly LastQualifyingEnd(
        SeriesAdvancementRows rows, AdvancementStageRow last, StageTournamentFacts chosen)
        => chosen.TournamentId == last.TournamentId ? chosen.EndDate : rows.LastQualifyingEndDate!.Value;
}