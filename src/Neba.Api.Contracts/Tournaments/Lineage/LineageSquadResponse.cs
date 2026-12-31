namespace Neba.Api.Contracts.Tournaments.Lineage;

/// <summary>One squad's share of the lineage.</summary>
public sealed record LineageSquadResponse
{
    /// <summary>The squad.</summary>
    public required string SquadId { get; init; }

    /// <summary>When it bowls, on Eastern time.</summary>
    public required DateTimeOffset StartsAt { get; init; }

    /// <summary>Paying bowlers.</summary>
    public required int Entries { get; init; }

    /// <summary>Qualifying games each; null when unknown.</summary>
    public int? GamesPerSquad { get; init; }

    /// <summary>Games paid for but not bowled.</summary>
    public required int GamesNotFinished { get; init; }

    /// <summary>Games billed; null when unknown.</summary>
    public int? Games { get; init; }

    /// <summary>Bowled or Projected.</summary>
    public required string Source { get; init; }
}
