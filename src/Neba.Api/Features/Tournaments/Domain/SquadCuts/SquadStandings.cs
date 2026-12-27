namespace Neba.Api.Features.Tournaments.Domain.SquadCuts;

internal sealed record SquadStandings(
    SquadId SquadId,
    int Entries,
    int? GamesPerSquad,
    int? Spots,
    int? Advancing,
    int? CutScore,
    IReadOnlyList<Standing> Finished,
    IReadOnlyList<Standing> DidNotFinish);
