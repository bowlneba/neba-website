namespace Neba.Api.Contracts.Tournaments.SetTournamentOilPattern;

/// <summary>
/// Sets a tournament's oil pattern, replacing any it has.
/// </summary>
public sealed record SetTournamentOilPatternRequest
{
    /// <summary>The ULID string identifying the tournament.</summary>
    /// <example>01JX0000000000000000000001</example>
    public required string Id { get; init; }

    /// <summary>The pattern and its reveal time.</summary>
    public required SetTournamentOilPatternInput Pattern { get; init; }
}
