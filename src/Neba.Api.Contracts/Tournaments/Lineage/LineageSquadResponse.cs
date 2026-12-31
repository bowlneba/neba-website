namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>One squad's share of the lineage.</summary>
public sealed record LineageSquadResponse
{
    /// <summary>The squad.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W3A</example>
    public required string SquadId { get; init; }

    /// <summary>When it bowls, on Eastern time.</summary>
    /// <example>2026-10-17T09:00:00-04:00</example>
    public required DateTimeOffset StartsAt { get; init; }

    /// <summary>Paying bowlers.</summary>
    /// <example>34</example>
    public required int Entries { get; init; }

    /// <summary>Qualifying games each; null when unknown.</summary>
    /// <example>5</example>
    public int? GamesPerSquad { get; init; }

    /// <summary>Games paid for but not bowled.</summary>
    /// <example>0</example>
    public required int GamesNotFinished { get; init; }

    /// <summary>Games billed; null when unknown.</summary>
    /// <example>170</example>
    public int? Games { get; init; }

    /// <summary>Bowled or Projected.</summary>
    /// <example>Bowled</example>
    public required string Source { get; init; }
}