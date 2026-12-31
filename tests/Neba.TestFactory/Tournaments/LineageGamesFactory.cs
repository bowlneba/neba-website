using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;

namespace Neba.TestFactory.Tournaments;

public static class LineageGamesFactory
{
    public const string ValidSquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W3A";

    internal static LineageSquadGames Squad(
        SquadId? squadId = null,
        DateTimeOffset? startsAtUtc = null,
        int entries = 100,
        int? gamesPerSquad = 5,
        int gamesNotFinished = 2,
        int? games = 498,
        LineageSource source = LineageSource.Bowled,
        int? teams = null)
        => new(
            squadId ?? new SquadId(ValidSquadId),
            startsAtUtc ?? LineageSquadFactsFactory.ValidBowlingDateTimeUtc,
            entries, gamesPerSquad, gamesNotFinished, games, source, teams);

    /// <summary>One bowled squad with projected finals by default.</summary>
    internal static LineageGames Create(
        IReadOnlyList<LineageSquadGames>? squads = null,
        int? finalsGames = 62,
        LineageSource finalsSource = LineageSource.Projected,
        bool canTypeFinalsGames = false,
        int? finalistCount = 32)
        => new(squads ?? [Squad()], finalsGames, finalsSource, canTypeFinalsGames, finalistCount);
}
