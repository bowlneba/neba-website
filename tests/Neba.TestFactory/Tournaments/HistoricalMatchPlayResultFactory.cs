using Bogus;

using Neba.Api.Database.Entities;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.Tournaments;

public static class HistoricalMatchPlayResultFactory
{
    public const short ValidRound = 2;
    public const int ValidScore = 200;
    public const int ValidGames = 1;
    public const int ValidHighGame = 200;

    internal static HistoricalMatchPlayResult Create(
        Bowler? bowler = null,
        Tournament? tournament = null,
        short? round = null,
        int? score = null,
        int? games = null,
        int? highGame = null,
        bool won = true,
        bool forfeited = false)
        => new()
        {
            Bowler = bowler ?? BowlerFactory.Create(),
            Tournament = tournament ?? TournamentFactory.Create(),
            Round = round ?? ValidRound,
            Score = score ?? ValidScore,
            Games = games ?? ValidGames,
            HighGame = highGame ?? ValidHighGame,
            Won = won,
            Forfeited = forfeited,
        };

    internal static IReadOnlyCollection<HistoricalMatchPlayResult> Bogus(
        int count,
        IReadOnlyCollection<Bowler>? bowlers = null,
        IReadOnlyCollection<Tournament>? tournaments = null,
        int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        var bowlersToUse = bowlers?.ToArray() ?? [.. BowlerFactory.Bogus(count, seed)];
        var tournamentsToUse = tournaments?.ToArray() ?? [.. TournamentFactory.Bogus(count, seed)];

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var score = faker.Random.Int(100, 300);
            return Create(
                bowlersToUse[i % bowlersToUse.Length],
                tournamentsToUse[i % tournamentsToUse.Length],
                score: score,
                highGame: score,
                won: faker.Random.Bool());
        })];
    }
}
