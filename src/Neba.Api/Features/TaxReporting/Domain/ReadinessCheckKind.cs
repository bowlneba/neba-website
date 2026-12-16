using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A reason a tax year is not ready to file. Only a warning leaves the year ready.</summary>
internal sealed class ReadinessCheckKind
    : SmartEnum<ReadinessCheckKind>
{
    public static readonly ReadinessCheckKind NoThreshold = new(
        ReadinessCheckKindValues.NoThreshold, 0, "No threshold is set for this year.");

    public static readonly ReadinessCheckKind TournamentNotFinished = new(
        ReadinessCheckKindValues.TournamentNotFinished, 1, "This tournament is not finished.");

    public static readonly ReadinessCheckKind ResultsNotRecorded = new(
        ReadinessCheckKindValues.ResultsNotRecorded, 2, "This tournament is finished, but its results are not recorded.");

    public static readonly ReadinessCheckKind SeriesWithoutPlacement = new(
        ReadinessCheckKindValues.SeriesWithoutPlacement, 3,
        "This Series has no Placement Round, or its Placement tournament was cancelled, so its payout dates are unknown.");

    public static readonly ReadinessCheckKind SeriesPayoutNotSettled = new(
        ReadinessCheckKindValues.SeriesPayoutNotSettled, 4, "These Series payouts are not settled. The step named here is not Official.");

    public static readonly ReadinessCheckKind SeriesPlacementStale = new(
        ReadinessCheckKindValues.SeriesPlacementStale, 5, "This Series' Placement Round is Official but marked stale. Review it.", isWarning: true);

    public static readonly ReadinessCheckKind SkippedResultRows = new(
        ReadinessCheckKindValues.SkippedResultRows, 6, "Some of this tournament's results could not be recorded on the website.");

    public static readonly ReadinessCheckKind TinNotVerified = new(
        ReadinessCheckKindValues.TinNotVerified, 7, "These bowlers need a 1099, and their name and SSN are not verified.", isWarning: true);

    private ReadinessCheckKind(string name, int value, string message, bool isWarning = false)
        : base(name, value)
    {
        Message = message;
        IsWarning = isWarning;
    }

    /// <summary>What staff read. Never holds a name or an amount.</summary>
    public string Message { get; }

    /// <summary>True when the check never blocks readiness.</summary>
    public bool IsWarning { get; }
}