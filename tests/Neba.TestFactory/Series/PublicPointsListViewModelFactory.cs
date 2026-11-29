using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class PublicPointsListViewModelFactory
{
    public static PublicPointsListViewModel Create(
        DateOnly? asOf = null,
        IReadOnlyList<PointsListBowlerViewModel>? bowlers = null)
        => new(asOf ?? new DateOnly(2025, 6, 28), bowlers ?? [PointsListBowlerViewModelFactory.Create()]);

    public static IReadOnlyList<PublicPointsListViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlers: PointsListBowlerViewModelFactory.Bogus(2, faker.Random.Int())))];
    }
}