using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>When a Series payout counts as paid, and whether the Series' payouts for a year are settled.</summary>
internal static class SeriesPayoutSettlement
{
    public static PayoutStep StepFor(SeriesPayoutFacts series, int position)
        => SeriesPayoutRules.SettledBy(position, series.FinalistCount);

    /// <summary>No Placement stage, or its tournament was Cancelled: the payout dates cannot come from it.</summary>
    public static bool HasUnknownPayoutDate(SeriesPayoutFacts series)
        => !series.HasPlacementStage || series.PlacementTournamentCancelled;

    /// <summary>The year anchor for a Series without a usable Placement Round.</summary>
    public static DateOnly? FallbackDate(SeriesPayoutFacts series)
        => series.FinaleDate ?? series.LatestStageEndDate;

    /// <summary>
    /// The Series Payout Date: the Placement tournament's end date for a position the Placement Round settles, the
    /// Finale date for one the Finale settles. The earnings reader's SQL copies this; a pin test holds them together.
    /// </summary>
    public static DateOnly? PayoutDate(SeriesPayoutFacts series, int position)
        => HasUnknownPayoutDate(series) ? FallbackDate(series) : StepDate(series, position);

    private static DateOnly? StepDate(SeriesPayoutFacts series, int position)
        => StepFor(series, position) == PayoutStep.Finale
            ? series.FinaleDate
            : series.PlacementTournamentEndDate;

    public static IReadOnlyList<ReadinessCheck> Check(SeriesPayoutFacts series, int year)
    {
        var window = TaxYear.Window(year);

        if (HasUnknownPayoutDate(series))
        {
            return FallbackDate(series) is { } anchor && window.Contains(anchor)
                ? [ForSeries(series, ReadinessCheckKind.SeriesWithoutPlacement, anchor, step: null)]
                : [];
        }

        List<ReadinessCheck> checks = [];
        var steps = PayingSteps(series);

        if (steps.Contains(PayoutStep.Placement)
            && series.PlacementTournamentEndDate is { } placementDate
            && window.Contains(placementDate))
        {
            if (!series.PlacementOfficial)
            {
                checks.Add(ForSeries(series, ReadinessCheckKind.SeriesPayoutNotSettled, placementDate, PayoutStep.Placement));
            }
            else if (series.PlacementStale)
            {
                checks.Add(ForSeries(series, ReadinessCheckKind.SeriesPlacementStale, placementDate, PayoutStep.Placement));
            }
        }

        if (steps.Contains(PayoutStep.Finale)
            && series.FinaleDate is { } finaleDate
            && window.Contains(finaleDate)
            && !series.FinaleOfficial)
        {
            checks.Add(ForSeries(series, ReadinessCheckKind.SeriesPayoutNotSettled, finaleDate, PayoutStep.Finale));
        }

        return checks;
    }

    // The steps that pay someone. With no prize fund yet, the Placement Round still has to settle.
    private static HashSet<PayoutStep> PayingSteps(SeriesPayoutFacts series)
    {
        var steps = series.PrizeFundPositions.Select(position => StepFor(series, position)).ToHashSet();
        if (steps.Count == 0)
        {
            steps.Add(PayoutStep.Placement);
        }

        return steps;
    }

    private static ReadinessCheck ForSeries(SeriesPayoutFacts series, ReadinessCheckKind kind, DateOnly date, PayoutStep? step)
        => new()
        {
            Kind = kind,
            SubjectId = series.SeriesId.Value.ToString(),
            SubjectName = series.SeriesName,
            Details = [new ReadinessDetail { Step = step, Date = date }],
        };
}