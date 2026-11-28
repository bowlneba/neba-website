using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.GetSeriesAdvancers;

/// <summary>
/// The public view of advancement: names, saved payouts and the Champion, for each Official Stage (entries, standings or
/// positions by kind), and the prize fund not yet paid. Finalists carry no order, place or amount until the Finale is Official.
/// </summary>
internal sealed class GetSeriesAdvancersQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<GetSeriesAdvancersQuery, ErrorOr<SeriesAdvancersDto>>
{
    public async Task<ErrorOr<SeriesAdvancersDto>> HandleAsync(
        GetSeriesAdvancersQuery query, CancellationToken cancellationToken)
    {
        var rows = await SeriesAdvancementReader.ReadPublicAsync(appDbContext, query.SeriesId, cancellationToken);
        if (rows is null)
        {
            return SeriesErrors.NotFound(query.SeriesId);
        }

        var stages = rows.Stages
            .Where(s => s.Status == StageStatus.Official)
            .OrderBy(s => s.Order)
            .Select(stage => new StageAdvancersDto(
                stage.StageId,
                stage.Order,
                stage.Kind.Name,
                AdvancersOf(rows, stage)))
            .ToList();

        var finaleOfficial = rows.Header.FinaleOfficialAt is not null;
        var placementOfficial = rows.Stages.Any(s => s.Kind == StageKind.Placement && s.Status == StageStatus.Official);

        var champion = placementOfficial
            ? rows.Positions.FirstOrDefault(p => SeriesPayoutRules.IsChampion(
                p.Position, p.FinalePosition, rows.Header.FinalistCount is not null, placementOfficial, finaleOfficial))
            : null;

        return new SeriesAdvancersDto(stages)
        {
            PointsList = PointsListOf(rows),
            PrizeFund = UnpaidPrizeFund(rows, placementOfficial, finaleOfficial),
            Champion = champion is null ? null : new SeriesChampionDto(champion.BowlerId, champion.BowlerName.ToDisplayName()),
        };
    }

    private static PublicPointsListDto? PointsListOf(SeriesAdvancementRows rows)
        => rows.Header is { PointsListStatus: var status, BackfillAsOf: { } asOf } && status == StageStatus.Official
            ? new PublicPointsListDto(asOf, [.. rows.FieldEntries
                .Where(e => e.SourceStageId is null)
                .InFieldOrder(
                    e => e.Place,
                    e => e.BackfillPoints,
                    e => e.BowlerName.LastName,
                    e => e.BowlerName.FirstName,
                    e => e.BowlerId.Value)
                .Select(e => new PointsListBowlerDto(e.BowlerId, e.BowlerName.ToDisplayName(), e.BackfillPoints ?? 0))])
            : null;

    private static List<AdvancerDto> AdvancersOf(SeriesAdvancementRows rows, AdvancementStageRow stage)
    {
        if (stage.Kind == StageKind.Qualifying)
        {
            // A bowler who already advanced from an earlier Stage sits in place, marked, as in the admin view.
            var entries = rows.FieldEntries
                .Where(e => e.SourceStageId == stage.StageId)
                .Select(e => (
                    Name: e.BowlerName,
                    Advancer: new AdvancerDto(e.BowlerId, e.BowlerName.ToDisplayName(), e.Place, null, true, null)));

            var alreadyAdvanced = rows.AlreadyAdvanced
                .Where(a => a.StageId == stage.StageId)
                .Select(a => (
                    Name: a.BowlerName,
                    Advancer: new AdvancerDto(
                        a.BowlerId, a.BowlerName.ToDisplayName(), a.Place, null, false,
                        rows.Stages.Single(s => s.StageId == a.EarlierStageId).Order)));

            return [.. entries.Concat(alreadyAdvanced)
                .InFieldOrder(
                    x => x.Advancer.Place,
                    _ => null,
                    x => x.Name.LastName,
                    x => x.Name.FirstName,
                    x => x.Advancer.BowlerId.Value)
                .Select(x => x.Advancer)];
        }

        if (stage.Kind == StageKind.Survivor)
        {
            // The full standings, as in the admin view.
            return [.. rows.SurvivorOutcomes
                .Where(o => o.StageId == stage.StageId)
                .Select(o => new AdvancerDto(o.BowlerId, o.BowlerName.ToDisplayName(), null, o.BlockTotal, o.Advanced, null))
                .OrderByDescending(a => a.BlockTotal ?? int.MinValue)
                .ThenBy(a => a.BowlerName, StringComparer.Ordinal)
                .ThenBy(a => a.BowlerId.Value)];
        }

        return PlacementAdvancers(rows);
    }

    // A step that has paid shows its payouts in the standings, so its prize fund rows drop out.
    private static List<SeriesPrizeDto> UnpaidPrizeFund(SeriesAdvancementRows rows, bool placementOfficial, bool finaleOfficial)
    {
        if (finaleOfficial)
        {
            return [];
        }

        var finalistCount = rows.Header.FinalistCount;

        return [.. rows.PrizeFund
            .Where(p => !placementOfficial || SeriesPayoutRules.SettledBy(p.Position, finalistCount) == PayoutStep.Finale)
            .OrderBy(p => p.Position)
            .Select(p => new SeriesPrizeDto(p.Position, p.Amount))];
    }

    // Until the Finale is Official, finalists carry no order, place or amount, and are listed by name so row order says nothing.
    private static List<AdvancerDto> PlacementAdvancers(SeriesAdvancementRows rows)
    {
        var finaleOfficial = rows.Header.FinaleOfficialAt is not null;
        var paid = rows.Payouts.ToDictionary(p => p.BowlerId, p => p.Amount);

        var hidden = rows.Positions
            .Where(p => SeriesPayoutRules.HidesFinalist(p.IsFinalist, finaleOfficial))
            .OrderBy(p => p.BowlerName.LastName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.BowlerName.FirstName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.BowlerId.Value)
            .Select(p => new AdvancerDto(p.BowlerId, p.BowlerName.ToDisplayName(), null, null, true, null)
            {
                IsFinalist = true,
            });

        var ranked = rows.Positions
            .Where(p => !SeriesPayoutRules.HidesFinalist(p.IsFinalist, finaleOfficial))
            .Select(p => (Row: p, Standing: finaleOfficial ? p.FinalePosition ?? p.Position : p.Position))
            .OrderBy(x => x.Standing)
            .ThenBy(x => x.Row.BowlerId.Value)
            .Select(x => new AdvancerDto(x.Row.BowlerId, x.Row.BowlerName.ToDisplayName(), x.Row.TournamentPlace, null, x.Row.IsFinalist == true, null)
            {
                Position = x.Standing,
                Bowled = x.Row.Bowled,
                IsFinalist = x.Row.IsFinalist,
                Amount = paid.TryGetValue(x.Row.BowlerId, out var amount) ? amount : (decimal?)null,
            });

        return [.. hidden.Concat(ranked)];
    }
}
