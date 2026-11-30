using Neba.Api.Features.Series.Domain;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.TestFactory.Series;

public static class SeriesOfficialExtensions
{
    extension(SeriesAggregate series)
    {
        /// <summary>
        /// Marks Stages Official in order until one cannot be made Official (not computed, stale, an earlier Stage not Official,
        /// or the last Qualifying Stage before the Backfill). Stands in for a person reviewing each Stage, and first sets any
        /// prize amount the Placement Stage needs and the fund does not have.
        /// </summary>
        public AdvanceResult MakeReadyStagesOfficial(DateTimeOffset now)
        {
            ArgumentNullException.ThrowIfNull(series);

            var official = new List<SeriesStageId>();
            var payoutsSaved = 0;
            var changedStandings = false;

            foreach (var stage in series.Stages.OrderBy(s => s.Order))
            {
                if (stage.Status == StageStatus.Official)
                {
                    continue;
                }

                if (stage.Kind != StageKind.Qualifying)
                {
                    MarkPointsListIfReady(series, now);
                }

                if (series.MakeOfficialBlocker(stage) is not null)
                {
                    break;
                }

                if (stage.Kind == StageKind.Placement)
                {
                    SetMissingPlacementAmounts(series);
                }

                var result = series.MakeOfficial(stage.Id, series.Version, now);
                if (result.IsError)
                {
                    throw new InvalidOperationException(result.FirstError.Description);
                }

                official.Add(stage.Id);
                payoutsSaved += result.Value.PayoutsSavedCount;
                changedStandings |= result.Value.PayoutsOrStandingsChanged;
            }

            MarkPointsListIfReady(series, now); // a Series with no Stage after Qualifying

            return official.Count == 0
                ? AdvanceResult.None
                : new AdvanceResult
                {
                    Changed = true,
                    StatusChanged = true,
                    OfficialStageIds = official,
                    PayoutsSavedCount = payoutsSaved,
                    PayoutsOrStandingsChanged = changedStandings,
                    Version = series.Version,
                };
        }
    }

    private static void MarkPointsListIfReady(SeriesAggregate series, DateTimeOffset now)
    {
        if (series.PointsListStatus != StageStatus.Computed || series.MakePointsListOfficialBlocker() is not null)
        {
            return;
        }

        var marked = series.MakePointsListOfficial(series.Version, now);
        if (marked.IsError)
        {
            throw new InvalidOperationException(marked.FirstError.Description);
        }
    }

    private static void SetMissingPlacementAmounts(SeriesAggregate series)
    {
        var missing = series.Positions
            .Where(p => SeriesPayoutRules.SettledBy(p.Position, series.Finale?.FinalistCount) == PayoutStep.Placement
                && series.PrizeFund.All(a => a.Position != p.Position))
            .Select(p => SeriesPrizeDefinitionFactory.Create(p.Position))
            .ToList();

        if (missing.Count == 0)
        {
            return;
        }

        // SetPrizeFund replaces the whole grid, so the existing rows go too.
        var rows = series.PrizeFund
            .Select(a => SeriesPrizeDefinitionFactory.Create(a.Position, a.Amount))
            .Concat(missing)
            .ToList();

        var set = series.SetPrizeFund(rows, series.Version);
        if (set.IsError)
        {
            throw new InvalidOperationException(set.FirstError.Description);
        }
    }
}