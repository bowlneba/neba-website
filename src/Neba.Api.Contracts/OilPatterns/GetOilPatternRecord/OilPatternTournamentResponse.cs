namespace Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;

/// <summary>A tournament using a pattern.</summary>
public sealed record OilPatternTournamentResponse
{
    /// <summary>ID.</summary><example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string TournamentId { get; init; }

    /// <summary>Name.</summary><example>Spring Classic</example>
    public required string Name { get; init; }

    /// <summary>Season.</summary><example>2026 Season</example>
    public required string Season { get; init; }

    /// <summary>First day.</summary><example>2026-03-14</example>
    public required DateOnly StartDate { get; init; }

    /// <summary>Last day.</summary><example>2026-03-15</example>
    public required DateOnly EndDate { get; init; }
}
