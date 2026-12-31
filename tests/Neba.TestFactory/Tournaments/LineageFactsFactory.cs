using Bogus;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;

namespace Neba.TestFactory.Tournaments;

public static class LineageFactsFactory
{
    public const short ValidGamesPerSquad = 5;

    public static readonly DateTimeOffset ValidNow = new(2026, 10, 1, 12, 0, 0, TimeSpan.Zero);

    /// <summary>A scheduled singles tournament, five games a squad, before any squad bowls.</summary>
    internal static LineageFacts Create(
        TournamentType? tournamentType = null,
        TournamentStatus? status = null,
        short? gamesPerSquad = ValidGamesPerSquad,
        IReadOnlyList<LineageSquadFacts>? squads = null,
        LineageFinalsFacts? finals = null,
        int? typedFinalsGames = null,
        DateTimeOffset? now = null)
        => new(
            tournamentType ?? TournamentType.Singles,
            status ?? TournamentStatus.Scheduled,
            gamesPerSquad,
            squads ?? [LineageSquadFactsFactory.Create()],
            finals ?? Finals(),
            typedFinalsGames,
            now ?? ValidNow);

    /// <summary>Finals with nothing bowled and no finalist count by default.</summary>
    internal static LineageFinalsFacts Finals(
        int bowledGames = 0,
        bool isDecided = false,
        bool isMissingScores = false,
        int? finalistCount = null)
        => new(bowledGames, isDecided, isMissingScores, finalistCount);

    internal static IReadOnlyCollection<LineageFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            squads: [.. LineageSquadFactsFactory.Bogus(faker.Random.Int(1, 4), faker.Random.Int())],
            finals: Finals(finalistCount: faker.Random.Int(8, 64))))];
    }
}
