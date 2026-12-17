using Neba.Api.Contracts.Stats.GetSeasonStats;

namespace Neba.TestFactory.Stats;

public static class SeasonAtAGlanceResponseFactory
{
    public const int ValidTotalEntries = 245;
    public const decimal ValidTotalPrizeMoney = 18500m;

    public static SeasonAtAGlanceResponse Create(
        int? totalEntries = null,
        decimal? totalPrizeMoney = null,
        decimal? scholarshipPrizeMoney = null)
        => new()
        {
            TotalEntries = totalEntries ?? ValidTotalEntries,
            TotalPrizeMoney = totalPrizeMoney ?? ValidTotalPrizeMoney,
            ScholarshipPrizeMoney = scholarshipPrizeMoney ?? 0m
        };

    internal static IReadOnlyCollection<SeasonAtAGlanceResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new SeasonAtAGlanceResponse
        {
            TotalEntries = faker.Random.Int(50, 500),
            TotalPrizeMoney = faker.Random.Decimal(5000, 50000),
            ScholarshipPrizeMoney = 0m
        })];
    }

    public static IReadOnlyCollection<SeasonAtAGlanceResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}