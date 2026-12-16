namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// The kinds of readiness check, as the API sends them. The API's ReadinessCheckKind builds from these, and the website
/// labels check details by them.
/// </summary>
public static class ReadinessCheckKindValues
{
    /// <summary>No threshold is set for the year.</summary>
    public const string NoThreshold = "noThreshold";

    /// <summary>A tournament ending in the year is not finished.</summary>
    public const string TournamentNotFinished = "tournamentNotFinished";

    /// <summary>A finished tournament has no recorded results.</summary>
    public const string ResultsNotRecorded = "resultsNotRecorded";

    /// <summary>A Series has no usable Placement Round, so its payout dates are unknown.</summary>
    public const string SeriesWithoutPlacement = "seriesWithoutPlacement";

    /// <summary>A Series payout step is not Official.</summary>
    public const string SeriesPayoutNotSettled = "seriesPayoutNotSettled";

    /// <summary>A Series' Placement Round is Official but marked stale (a warning).</summary>
    public const string SeriesPlacementStale = "seriesPlacementStale";

    /// <summary>Result rows of a tournament could not be recorded on the website.</summary>
    public const string SkippedResultRows = "skippedResultRows";

    /// <summary>A bowler who needs a tax form has no verified name and SSN (a warning).</summary>
    public const string TinNotVerified = "tinNotVerified";
}