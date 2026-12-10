using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>What the readiness check needs to know about one Series' payouts.</summary>
internal sealed record SeriesPayoutFacts
{
    public required SeriesId SeriesId { get; init; }

    public required string SeriesName { get; init; }

    public required bool HasPlacementStage { get; init; }

    /// <summary>The Placement tournament's end date; null when there is no Placement stage.</summary>
    public DateOnly? PlacementTournamentEndDate { get; init; }

    public required bool PlacementTournamentCancelled { get; init; }

    public required bool PlacementOfficial { get; init; }

    public required bool PlacementStale { get; init; }

    /// <summary>Null when the Series has no Finale. Set together with <see cref="FinaleDate"/>.</summary>
    public int? FinalistCount { get; init; }

    public DateOnly? FinaleDate { get; init; }

    /// <summary>True when <c>Series.FinaleOfficialAt</c> is set.</summary>
    public required bool FinaleOfficial { get; init; }

    /// <summary>The latest end date among the Series' stage tournaments; null with no stages.</summary>
    public DateOnly? LatestStageEndDate { get; init; }

    public required IReadOnlyCollection<int> PrizeFundPositions { get; init; }
}
