using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.ListSquadScores;

internal sealed record SquadScoreRowDto
{
    public required string BowlerName { get; init; }
    public required string? SideCutAbbreviation { get; init; }
    public required string? SideCutName { get; init; }
    /// <summary>Hex, such as #FBF592.</summary>
    public required string? SideCutColor { get; init; }
    /// <summary>Index 0 is game 1; null where there is no score.</summary>
    public required IReadOnlyList<int?> Games { get; init; }
    public required int Total { get; init; }
    public required bool Advances { get; init; }
    /// <summary>The earlier squad this bowler advanced from, if any.</summary>
    public required SquadId? AdvancedInSquadId { get; init; }
}