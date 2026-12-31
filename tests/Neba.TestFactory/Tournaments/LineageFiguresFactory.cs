using Bogus;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class LineageFiguresFactory
{
    public const int ValidEntries = 100;
    public const int ValidGamesPerSquad = 5;
    public const int ValidFinalsGames = 62;
    public const decimal ValidRate = TournamentLineageFactory.ValidRate;
    public static readonly DateTimeOffset ValidMadeAtUtc = new(2026, 10, 6, 15, 0, 0, TimeSpan.Zero);

    public static LineageFigures Create(
        int? entries = null,
        int? gamesPerSquad = ValidGamesPerSquad,
        int? gamesNotFinished = null,
        int? finalsGames = null,
        decimal? rate = null,
        decimal? trophyDonation = TournamentLineage.DefaultTrophyDonation,
        bool includesProjection = false,
        DateTimeOffset? madeAtUtc = null,
        TournamentArtifactId? artifactId = null)
    {
        var bowlers = entries ?? ValidEntries;
        var notFinished = gamesNotFinished ?? 0;
        var qualifying = (bowlers * (gamesPerSquad ?? ValidGamesPerSquad)) - notFinished;
        var finals = finalsGames ?? ValidFinalsGames;

        return new()
        {
            Entries = bowlers,
            GamesPerSquad = gamesPerSquad,
            GamesNotFinished = notFinished,
            QualifyingGames = qualifying,
            FinalsGames = finals,
            TotalGames = qualifying + finals,
            Rate = rate ?? ValidRate,
            TrophyDonation = trophyDonation,
            IncludesProjection = includesProjection,
            MadeAtUtc = madeAtUtc ?? ValidMadeAtUtc,
            ArtifactId = artifactId
        };
    }

    public static IReadOnlyCollection<LineageFigures> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            entries: faker.Random.Int(20, 200),
            finalsGames: faker.Random.Int(14, 126),
            rate: faker.Random.Int(10, 20) * 0.25m))];
    }
}
