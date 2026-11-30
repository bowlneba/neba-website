namespace Neba.Api.Features.Series.Domain;

/// <summary>What an advancement call did.</summary>
public sealed record AdvanceResult
{
    /// <summary>Nothing changed.</summary>
    public static AdvanceResult None { get; } = new();

    /// <summary>True when anything was written. <see cref="Series.Version"/> moved.</summary>
    public bool Changed { get; init; }

    /// <summary>True when a Stage's status changed. The handler evicts the tournaments cache.</summary>
    public bool StatusChanged { get; init; }

    /// <summary>Stages computed or recomputed with new output.</summary>
    public IReadOnlyList<SeriesStageId> ComputedStageIds { get; init; } = [];

    /// <summary>Stages marked stale.</summary>
    public IReadOnlyList<SeriesStageId> StaleStageIds { get; init; } = [];

    /// <summary>Stages made official.</summary>
    public IReadOnlyList<SeriesStageId> OfficialStageIds { get; init; } = [];

    /// <summary>
    /// Set when the Placement Round had to be calculated and its match play could not be read. Nothing may be saved.
    /// </summary>
    public string? PlacementPlayProblem { get; init; }

    /// <summary>The override an Add or Clear created.</summary>
    public StageOverrideId? OverrideId { get; init; }

    /// <summary>The point list override an Add or Clear created.</summary>
    public PointsListOverrideId? PointsListOverrideId { get; init; }

    /// <summary>The Series' version after the call. Zero for <see cref="None"/>.</summary>
    public int Version { get; init; }

    /// <summary>True when saved payouts or public standings changed. Evicts the season stats and Series caches.</summary>
    public bool PayoutsOrStandingsChanged { get; init; }

    /// <summary>True when the prize fund changed. Evicts the Series caches only; season stats count saved payouts.</summary>
    public bool PrizeFundChanged { get; init; }

    /// <summary>True for a write that computes nothing, such as a prize fund or Finale write.</summary>
    public bool ComputedNothing { get; init; }

    /// <summary>Payouts added or amended.</summary>
    public int PayoutsSavedCount { get; init; }

    /// <summary>Payouts deleted.</summary>
    public int PayoutsClearedCount { get; init; }
}