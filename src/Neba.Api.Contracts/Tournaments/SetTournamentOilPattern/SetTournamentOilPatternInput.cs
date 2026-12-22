namespace Neba.Api.Contracts.Tournaments.SetTournamentOilPattern;

/// <summary>
/// The pattern a tournament uses and when bowlers may see it.
/// </summary>
public sealed record SetTournamentOilPatternInput
{
    /// <summary>The ULID of a pattern in the library.</summary>
    /// <example>01JX0000000000000000000040</example>
    public required string OilPatternId { get; init; }

    /// <summary>When bowlers may see the pattern; null shows it at once.</summary>
    /// <example>2027-01-15T23:00:00+00:00</example>
    public DateTimeOffset? RevealDateTime { get; init; }
}
