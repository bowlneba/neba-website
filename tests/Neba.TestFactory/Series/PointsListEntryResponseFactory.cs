using Neba.Api.Contracts.Series.GetSeriesAdvancement;

namespace Neba.TestFactory.Series;

public static class PointsListEntryResponseFactory
{
    public const string ValidBowlerId = "01JBQ5Y7K3M9N2P4R6T8V0W2A2";
    public const string ValidBowlerName = "Pat Point";
    public const int ValidPoints = 412;

    public static PointsListEntryResponse Create(string? bowlerId = null, string? bowlerName = null, int? points = null)
        => new()
        {
            BowlerId = bowlerId ?? ValidBowlerId,
            BowlerName = bowlerName ?? ValidBowlerName,
            Points = points ?? ValidPoints,
        };

    public static IReadOnlyList<PointsListEntryResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            Ulid.BogusString(faker), faker.Name.FullName(), faker.Random.Int(1, 900)))];
    }
}
