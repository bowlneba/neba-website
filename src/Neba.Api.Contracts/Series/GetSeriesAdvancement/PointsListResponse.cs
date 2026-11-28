namespace Neba.Api.Contracts.Series.GetSeriesAdvancement;

/// <summary>The Bowler of the Year point list's status and bowlers.</summary>
public sealed record PointsListResponse
{
    /// <summary>The tournament whose end date the list uses.</summary>
    public required string TournamentId { get; init; }

    /// <summary>That tournament's name.</summary>
    public required string TournamentName { get; init; }

    /// <summary>That tournament's end date.</summary>
    public required DateOnly TournamentEndDate { get; init; }

    /// <summary>True when the Series chose the tournament; false when it is the last Qualifying tournament.</summary>
    public required bool IsChosenTournament { get; init; }

    /// <summary>The status name: Pending, Computed or Official.</summary>
    public required string Status { get; init; }

    /// <summary>True when the stored list may differ from a recompute.</summary>
    public required bool IsStale { get; init; }

    /// <summary>Why the chosen tournament can no longer date the list. Null when it can.</summary>
    public string? Problem { get; init; }

    /// <summary>The date the list was calculated as of. Null until it is.</summary>
    public DateOnly? AsOf { get; init; }

    /// <summary>The vacancies the Qualifying tournaments left. Null until all of them have computed.</summary>
    public int? VacancyCount { get; init; }

    /// <summary>When the list last computed.</summary>
    public DateTimeOffset? ComputedAt { get; init; }

    /// <summary>When the list became Official.</summary>
    public DateTimeOffset? OfficialAt { get; init; }

    /// <summary>True when the list is Computed, not stale, and every Qualifying tournament is Official.</summary>
    public required bool CanMakeOfficial { get; init; }

    /// <summary>The bowlers on the list, highest points first.</summary>
    public required IReadOnlyList<PointsListEntryResponse> Entries { get; init; }

    /// <summary>The admin picks on the list.</summary>
    public required IReadOnlyList<PointsListOverrideResponse> Overrides { get; init; }
}
