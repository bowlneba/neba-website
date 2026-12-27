using Bogus;

using Neba.Website.Server.Tournaments.Detail.Scores;

namespace Neba.TestFactory.Tournaments;

public static class SquadScoresViewModelFactory
{
    public static SquadScoresViewModel Create(
        IReadOnlyList<SquadSheetViewModel>? squads = null)
        => new(squads ?? [SquadSheetViewModelFactory.Create()]);

    public static IReadOnlyList<SquadScoresViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyList<SquadScoresViewModel> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(SquadSheetViewModelFactory.Bogus(2, faker)))];
    }
}