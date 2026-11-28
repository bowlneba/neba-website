using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

internal static class SeriesChampionDtoFactory
{
    public const string ValidBowlerName = "Dave Smith";

    public static SeriesChampionDto Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null)
        => new(bowlerId ?? BowlerId.New(), bowlerName ?? ValidBowlerName);

    internal static IReadOnlyList<SeriesChampionDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(new BowlerId(Ulid.BogusString(faker)), faker.Name.FullName()))];
    }

    public static IReadOnlyList<SeriesChampionDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
