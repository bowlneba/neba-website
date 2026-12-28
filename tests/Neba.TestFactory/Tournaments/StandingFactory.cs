using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.TestFactory.Tournaments;

public static class StandingFactory
{
    /// <summary>A bowler with a finished five-game squad by default.</summary>
    /// <param name="competitorId">A new id when null.</param>
    /// <param name="games">Five games of 200 when null.</param>
    /// <param name="advances">False when null.</param>
    /// <param name="advancedInSquadId">The earlier squad advanced from; none when null.</param>
    internal static Standing Create(
        Ulid? competitorId = null,
        IReadOnlyList<GameScore>? games = null,
        bool? advances = null,
        SquadId? advancedInSquadId = null)
        => new(
            competitorId ?? Ulid.NewUlid(),
            games ?? CompetitorGamesFactory.Create().Games,
            advances ?? false,
            advancedInSquadId);
}
