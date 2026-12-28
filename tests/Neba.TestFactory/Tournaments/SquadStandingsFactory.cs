using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.TestFactory.Tournaments;

public static class SquadStandingsFactory
{
    public const int ValidGamesPerSquad = 5;

    internal static SquadStandings Create(
        SquadId? squadId = null,
        IReadOnlyList<Standing>? finished = null,
        IReadOnlyList<Standing>? didNotFinish = null)
    {
        finished ??= [StandingFactory.Create()];
        didNotFinish ??= [];

        return new(
            squadId ?? SquadId.New(),
            finished.Count + didNotFinish.Count,
            ValidGamesPerSquad,
            Spots: null,
            Advancing: null,
            CutScore: null,
            finished,
            didNotFinish);
    }
}
