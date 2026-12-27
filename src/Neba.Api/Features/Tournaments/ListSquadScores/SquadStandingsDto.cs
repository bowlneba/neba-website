using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.ListSquadScores;

internal sealed record SquadStandingsDto
{
    public required SquadId SquadId { get; init; }
    public required DateTimeOffset StartsAt { get; init; }
    public required int? GamesPerSquad { get; init; }
    public required int Entries { get; init; }
    public required int? Spots { get; init; }
    public required int? Advancing { get; init; }
    public required int? CutScore { get; init; }
    public required IReadOnlyCollection<SquadScoreRowDto> Finished { get; init; }
    public required IReadOnlyCollection<SquadScoreRowDto> DidNotFinish { get; init; }
}