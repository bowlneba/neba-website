using Neba.Api.Contracts.Series.CreatePointsListOverride;

namespace Neba.TestFactory.Series;

public static class CreatePointsListOverrideRequestFactory
{
    public static CreatePointsListOverrideRequest Create(
        string? id = null,
        CreatePointsListOverrideInput? pointsListOverride = null)
        => new()
        {
            Id = id ?? Ulid.NewUlid().ToString(),
            PointsListOverride = pointsListOverride ?? CreatePointsListOverrideInputFactory.Create(),
        };

    public static IReadOnlyList<CreatePointsListOverrideRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            id: Ulid.BogusString(faker),
            pointsListOverride: CreatePointsListOverrideInputFactory.Bogus(1, faker.Random.Int())[0]))];
    }
}