using ErrorOr;

namespace Neba.Api.Features.Series.Domain;

internal enum PayoutStep
{
    Placement,
    Finale,
}

/// <summary>Payout rules the writes and the reads share.</summary>
internal static class SeriesPayoutRules
{
    public const int MaxPosition = 200;
    public const decimal MaxAmount = 99_999.99m;

    public static bool IsValidPosition(int position)
        => position is > 0 and <= MaxPosition;

    public static bool IsValidAmount(decimal amount)
        => amount is >= 0 and <= MaxAmount && decimal.Round(amount, 2) == amount;

    public static bool? IsFinalist(int computedPosition, int? finalistCount)
        => finalistCount is { } count ? computedPosition <= count : null;

    public static PayoutStep SettledBy(int position, int? finalistCount)
        => position <= (finalistCount ?? 0) ? PayoutStep.Finale : PayoutStep.Placement;

    public static bool HidesFinalist(bool? isFinalist, bool finaleOfficial)
        => isFinalist == true && !finaleOfficial;

    public static bool IsChampion(
        int position, int? finalePosition, bool hasFinale, bool placementOfficial, bool finaleOfficial)
        => hasFinale
            ? finaleOfficial && finalePosition == 1
            : placementOfficial && position == 1;

    public static int ExpectedPositionCount(int positionCount, int? lastSurvivorAdvancingCount)
        => positionCount > 0 ? positionCount : Math.Min(lastSurvivorAdvancingCount ?? 0, MaxPosition);

    public static Error? ReplaceFinalistBlocker(bool placementOfficial, bool finaleOfficial)
    {
        return (placementOfficial, finaleOfficial) switch
        {
            (false, _) => SeriesPayoutErrors.PlacementNotOfficial,
            (_, true) => SeriesPayoutErrors.FinaleAlreadyOfficial,
            _ => null,
        };
    }

    public static Error? FinaleOrderBlocker(bool placementOfficial)
        => placementOfficial ? null : SeriesPayoutErrors.PlacementNotOfficial;

    /// <summary>A replacement needs a finalist to take out and a bowler below the cut to put in.</summary>
    public static bool CanReplaceFinalist(bool placementOfficial, bool finaleOfficial, int finalistCount, int positionCount)
        => ReplaceFinalistBlocker(placementOfficial, finaleOfficial) is null && finalistCount > 0 && finalistCount < positionCount;

    public static bool CanEnterFinaleOrder(bool placementOfficial, int finalistCount)
        => FinaleOrderBlocker(placementOfficial) is null && finalistCount > 0;

    public static Error? MakeFinaleOfficialBlocker(bool placementOfficial, bool placementStale, bool orderEntered)
    {
        return (placementOfficial, placementStale, orderEntered) switch
        {
            (false, _, _) => SeriesPayoutErrors.PlacementNotOfficial,
            (_, true, _) => SeriesPayoutErrors.PlacementStale,
            (_, _, false) => SeriesPayoutErrors.OrderNotEntered,
            _ => null,
        };
    }
}