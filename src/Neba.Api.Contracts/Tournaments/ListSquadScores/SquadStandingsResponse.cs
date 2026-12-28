namespace Neba.Api.Contracts.Tournaments.ListSquadScores;

/// <summary>One squad's scores and squad cut.</summary>
public sealed record SquadStandingsResponse
{
    /// <summary>The squad's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2Y</example>
    public required string SquadId { get; init; }

    /// <summary>When the squad bowls, in Eastern time.</summary>
    /// <example>2027-01-09T09:00:00-05:00</example>
    public required DateTimeOffset StartsAt { get; init; }

    /// <summary>Games the squad bowls; null when the squad has no scores and none is recorded.</summary>
    /// <example>5</example>
    public int? GamesPerSquad { get; init; }

    /// <summary>Paid bowlers, plus anyone with a score and no registration.</summary>
    /// <example>93</example>
    public required int Entries { get; init; }

    /// <summary>Squad cut spots; null when there is no cut.</summary>
    /// <example>5</example>
    public int? Spots { get; init; }

    /// <summary>Bowlers who advance, ties included; null when there is no cut.</summary>
    /// <example>7</example>
    public int? Advancing { get; init; }

    /// <summary>The total needed to advance; null when there is no cut.</summary>
    /// <example>1100</example>
    public int? CutScore { get; init; }

    /// <summary>Bowlers with every game, in standings order. When nobody has every game, everyone, with no cut.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<SquadScoreRowResponse> Finished { get; init; }

    /// <summary>Bowlers short of games, who cannot advance.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<SquadScoreRowResponse> DidNotFinish { get; init; }

    /// <summary>True while nobody has every game yet, so the order is not a standing.</summary>
    /// <example>false</example>
    public required bool IsPartlyImported { get; init; }

    /// <summary>How many of the finished bowlers print above the cut line; null when there is no line.</summary>
    /// <example>7</example>
    public int? RowsAboveCut { get; init; }
}