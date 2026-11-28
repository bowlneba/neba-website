using Neba.Api.Contracts.Series.SetFinaleOrder;

namespace Neba.TestFactory.Series;

public static class SetFinaleOrderInputFactory
{
    public const int ValidVersion = 3;

    public static SetFinaleOrderInput Create(
        int? version = null,
        IReadOnlyList<string>? bowlerIds = null,
        bool? confirmChangeOfficial = null)
        => new()
        {
            Version = version ?? ValidVersion,
            BowlerIds = bowlerIds ?? [.. Enumerable.Range(0, SeriesFinaleDefinitionFactory.ValidFinalistCount).Select(_ => Ulid.NewUlid().ToString())],
            ConfirmChangeOfficial = confirmChangeOfficial ?? false,
        };

    internal static IReadOnlyCollection<SetFinaleOrderInput> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Random.Int(0, 50),
            [.. Enumerable.Range(0, SeriesFinaleDefinitionFactory.ValidFinalistCount).Select(_ => Ulid.BogusString(faker))],
            faker.Random.Bool()))];
    }

    public static IReadOnlyCollection<SetFinaleOrderInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
