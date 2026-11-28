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

        var lastQualifying = rows.Stages.Where(s => s.Kind == StageKind.Qualifying).MaxBy(s => s.Order);

        var ordered = rows.Stages.OrderBy(s => s.Order).ToList();

        var stages = ordered.ConvertAll(stage =>
        {
            var isLastQualifying = stage.StageId == lastQualifying?.StageId;

            // The Backfill belongs to the last Qualifying Stage.
            var entries = rows.FieldEntries
                .Where(e => e.SourceStageId == stage.StageId || (isLastQualifying && e.SourceStageId is null))
                .InFieldOrder(
                    e => e.Place,
                    e => e.BackfillPoints,
                    e => e.BowlerName.LastName,
                    e => e.BowlerName.FirstName,
                    e => e.BowlerId.Value)
                .Select(e => new FieldEntryDto(
                    e.BowlerId, e.BowlerName.ToDisplayName(), e.SourceStageId, e.Place, e.BackfillPoints, e.ViaOverride))
                .ToList();

            int? vacant = stage.SlotCount is { } slots
                ? slots - rows.FieldEntries.Count(e => e.SourceStageId == stage.StageId && !e.ViaOverride)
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
        });

        // Target field: a Qualifying Stage's stored slot total, else its advancing count times the team size.
        var targetField = rows.Stages
            .Where(s => s.Kind == StageKind.Qualifying)
            .Sum(s => s.SlotCount ?? (s.AdvancingCount ?? 0) * s.TournamentType.TeamSize);

        var finalistCount = rows.Header.FinalistCount;
        var prizes = rows.PrizeFund.ToDictionary(a => a.Position, a => a.Amount);
        var paid = rows.Payouts.ToDictionary(p => p.BowlerId, p => p.Amount); // one payout per bowler

        var positions = rows.Positions
            .OrderBy(p => p.Position)
            .ThenBy(p => p.BowlerId.Value)
            .Select(p => new SeriesPositionDto(p.BowlerId, p.BowlerName.ToDisplayName(), p.Position, p.Bowled, p.IsFinalist, p.TournamentPlace)
            {
                ComputedPosition = p.ComputedPosition,
                FinalePosition = p.FinalePosition,
                SettledBy = SeriesPayoutRules.SettledBy(p.Position, finalistCount).ToString(),
                PrizeAmount = prizes.TryGetValue(p.FinalePosition ?? p.Position, out var amount) ? amount : (decimal?)null,
                PaidAmount = paid.TryGetValue(p.BowlerId, out var paidAmount) ? paidAmount : (decimal?)null,
            })
            .ToList();

        AdvancementFinaleDto? finale = null;
        if (finalistCount is { } count)
        {
            var placement = rows.Stages.FirstOrDefault(s => s.Kind == StageKind.Placement);
            var placementOfficial = placement?.Status == StageStatus.Official;
            var finalists = rows.Positions.Where(p => p.IsFinalist == true).ToList();
            var officialAt = rows.Header.FinaleOfficialAt;

            finale = new AdvancementFinaleDto(
                count,
                officialAt,
                CanReplace: placementOfficial && officialAt is null && finalists.Count > 0 && finalists.Count < rows.Positions.Count,
                CanEnterOrder: placementOfficial && finalists.Count > 0,
                CanMarkOfficial: officialAt is null
                    && SeriesPayoutRules.MakeFinaleOfficialBlocker(
                        placementOfficial,
                        placement?.IsStale == true,
                        finalists.Count > 0 && finalists.TrueForAll(p => p.FinalePosition is not null)) is null);
        }

        return new SeriesAdvancementDto(rows.Header.Version, rows.Header.BackfillAsOf, targetField, stages, positions)
        {
            Finale = finale,
        };
    }
}
