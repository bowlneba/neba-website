using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.PrintSquadScores;

internal sealed record SquadScoreSheetDto
{
    public required string TournamentName { get; init; }
    public required string? BowlingCenterName { get; init; }
    /// <summary>PNG bytes; null prints the NEBA logo alone.</summary>
    public required byte[]? Logo { get; init; }
    public required DateTimeOffset PrintedAt { get; init; }
    public required SquadStandingsDto Standings { get; init; }
    /// <summary>Every squad's start, for "Advanced Sat 9 AM".</summary>
    public required IReadOnlyDictionary<SquadId, DateTimeOffset> SquadStarts { get; init; }
}
