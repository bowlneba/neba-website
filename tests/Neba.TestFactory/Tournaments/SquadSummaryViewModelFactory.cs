using Bogus;

using Neba.Website.Server.Tournaments.Detail.Scores;

namespace Neba.TestFactory.Tournaments;

public static class SquadSummaryViewModelFactory
{
    public static SquadSummaryViewModel Create(
        string? entries = null,
        string? spots = null,
        string? advancing = null)
        => new(entries ?? "8 entries", spots, advancing);

    public static IReadOnlyList<SquadSummaryViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyList<SquadSummaryViewModel> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            entries: faker.Random.Int(2, 90) + " entries",
            spots: faker.Random.Int(2, 9) + " spots"))];
    }
}