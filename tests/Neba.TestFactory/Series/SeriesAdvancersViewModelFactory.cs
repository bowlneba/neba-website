using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class SeriesAdvancersViewModelFactory
{
    public static SeriesAdvancersViewModel Create(
        IReadOnlyList<StageAdvancersViewModel>? stages = null,
        SeriesChampionViewModel? champion = null)
        => new(stages ?? [], champion);

    public static IReadOnlyList<SeriesAdvancersViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(StageAdvancersViewModelFactory.Bogus(1, faker.Random.Int())))];
    }
}