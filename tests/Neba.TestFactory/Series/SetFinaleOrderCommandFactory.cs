using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.SetFinaleOrder;

namespace Neba.TestFactory.Series;

internal static class SetFinaleOrderCommandFactory
{
    public const int ValidVersion = 3;

    public static SetFinaleOrderCommand Create(
        SeriesId? seriesId = null,
        int? version = null,
        IReadOnlyList<BowlerId>? bowlerIds = null,
        bool? confirmChangeOfficial = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            Version = version ?? ValidVersion,
            BowlerIds = bowlerIds ?? [.. Enumerable.Range(0, SeriesFinaleDefinitionFactory.ValidFinalistCount).Select(_ => BowlerId.New())],
            ConfirmChangeOfficial = confirmChangeOfficial ?? false,
        };

    internal static IReadOnlyCollection<SetFinaleOrderCommand> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new SeriesId(Ulid.BogusString(faker)),
            faker.Random.Int(0, 50),
            [.. Enumerable.Range(0, SeriesFinaleDefinitionFactory.ValidFinalistCount).Select(_ => new BowlerId(Ulid.BogusString(faker)))],
            faker.Random.Bool()))];
    }

    public static IReadOnlyCollection<SetFinaleOrderCommand> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
