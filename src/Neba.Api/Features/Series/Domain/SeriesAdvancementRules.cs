using ErrorOr;

using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series.Domain;

internal static class SeriesAdvancementRules
{
    /// <summary>The order of the first Stage before <paramref name="order"/> that is not Official, or null when all are.</summary>
    public static int? FirstUnofficialEarlierOrder(IEnumerable<(int Order, StageStatus Status)> stages, int order)
    {
        return stages
            .Where(s => s.Order < order && s.Status != StageStatus.Official)
            .Min(s => (int?)s.Order);
    }

    /// <summary>
    /// Why a Stage cannot be made Official, or null when it can. A Computed Stage that is not stale can be
    /// made Official once every earlier Stage is Official, and, for a Survivor or Placement Stage, once the
    /// point list is Official. Shared by the make-official write and the advancement read. An Official Stage is not checked here.
    /// </summary>
    public static Error? MakeOfficialBlocker(
        StageStatus status, bool isStale, bool awaitingPointsList, int? firstUnofficialEarlierOrder)
    {
        if (status != StageStatus.Computed)
        {
            return SeriesAdvancementErrors.OfficialStageNotComputed;
        }

        if (isStale)
        {
            return SeriesAdvancementErrors.OfficialStageStale;
        }

        if (firstUnofficialEarlierOrder is { } order)
        {
            return SeriesAdvancementErrors.OfficialEarlierStageNotOfficial(order);
        }

        return awaitingPointsList ? SeriesAdvancementErrors.OfficialAwaitingPointsList : null;
    }

    /// <summary>
    /// Why the point list cannot be made Official, or null when it can. Shared by the make-official write and the
    /// advancement read. An Official list is not checked here.
    /// </summary>
    public static Error? MakePointsListOfficialBlocker(StageStatus status, bool isStale, int? firstUnofficialEarlierOrder)
    {
        return (status != StageStatus.Computed, isStale) switch
        {
            (true, _) => SeriesAdvancementErrors.PointsListNotComputed,
            (_, true) => SeriesAdvancementErrors.PointsListStale,
            _ => firstUnofficialEarlierOrder is { } order ? SeriesAdvancementErrors.OfficialEarlierStageNotOfficial(order) : null,
        };
    }

    /// <summary>The slots a Qualifying tournament left open. A bowler added by override takes none of them.</summary>
    public static int Vacancies(int slotCount, int filledSlots)
        => slotCount - filledSlots;

    /// <summary>A Qualifying Stage's share of the target field: its stored slot total, else its advancing count times the team size.</summary>
    public static int TargetSlots(int? slotCount, int? advancingCount, int teamSize)
        => slotCount ?? (advancingCount ?? 0) * teamSize;

    /// <summary>
    /// Why a chosen tournament cannot date the point list, or null when it can. Shared by the Series write, the
    /// calculation and the admin read.
    /// </summary>
    /// <param name="seasonId">The Series' season.</param>
    /// <param name="chosen">The chosen tournament.</param>
    /// <param name="lastQualifyingId">The last Qualifying Stage's tournament.</param>
    /// <param name="lastQualifyingEnd">When that tournament ends.</param>
    /// <param name="finalsStart">When the first Survivor (else Placement) tournament starts, if the Series has one.</param>
    public static Error? PointsTournamentProblem(
        SeasonId seasonId,
        StageTournamentFacts chosen,
        TournamentId lastQualifyingId,
        DateOnly lastQualifyingEnd,
        DateOnly? finalsStart)
    {
        ArgumentNullException.ThrowIfNull(chosen);

        // Checked in order: the first true condition names the problem.
        return (
            chosen.SeasonId != seasonId,
            !chosen.StatsEligible,
            chosen.Status == TournamentStatus.Cancelled,
            chosen.TournamentId != lastQualifyingId && chosen.EndDate < lastQualifyingEnd,
            // The last Qualifying tournament is the default date, so naming it is allowed even on the day the finals start.
            chosen.TournamentId != lastQualifyingId && finalsStart is { } start && chosen.EndDate >= start) switch
        {
            (true, _, _, _, _) => SeriesAdvancementErrors.PointsTournamentNotInSeason,
            (_, true, _, _, _) => SeriesAdvancementErrors.PointsTournamentNotStatsEligible,
            (_, _, true, _, _) => SeriesAdvancementErrors.PointsTournamentCancelled,
            (_, _, _, true, _) => SeriesAdvancementErrors.PointsTournamentBeforeLastQualifying,
            (_, _, _, _, true) => SeriesAdvancementErrors.PointsTournamentNotBeforeFinals,
            _ => null,
        };
    }

    /// <summary>
    /// True once the points tournament can no longer change: the first Survivor Stage is Official, or, with no Survivor
    /// Stage, the Placement Stage is.
    /// </summary>
    public static bool PointsTournamentClosed(IEnumerable<(int Order, StageKind Kind, StageStatus Status)> stages)
        => stages.Where(s => s.Kind != StageKind.Qualifying)
            .OrderBy(s => s.Order)
            .Select(s => s.Status == StageStatus.Official)
            .FirstOrDefault();
}