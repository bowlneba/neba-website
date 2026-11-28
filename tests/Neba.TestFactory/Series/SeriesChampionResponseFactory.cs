using Neba.Api.Contracts.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

public static class SeriesChampionResponseFactory
{
    public const string ValidBowlerId = "01JBQ5Y7K3M9N2P4R6T8V0W4A1";
    public const string ValidBowlerName = "Dave Smith";

    public static SeriesChampionResponse Create(
        string? bowlerId = null,
        string? bowlerName = null)
        => new()
        {
            BowlerId = bowlerId ?? ValidBowlerId,
            BowlerName = bowlerName ?? ValidBowlerName,
        };

    internal static IReadOnlyList<SeriesChampionResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(Ulid.BogusString(faker), faker.Name.FullName()))];
    }

    public static IReadOnlyList<SeriesChampionResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
