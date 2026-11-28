using ErrorOr;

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
}