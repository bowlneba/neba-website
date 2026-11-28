using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.ReplaceFinalist;

namespace Neba.TestFactory.Series;

internal static class ReplaceFinalistCommandFactory
{
    public const int ValidVersion = 3;

    public static ReplaceFinalistCommand Create(
        SeriesId? seriesId = null,
        int? version = null,
        BowlerId? outgoingBowlerId = null,
        BowlerId? incomingBowlerId = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            Version = version ?? ValidVersion,
            OutgoingBowlerId = outgoingBowlerId ?? BowlerId.New(),
            IncomingBowlerId = incomingBowlerId ?? BowlerId.New(),
        };

    internal static IReadOnlyCollection<ReplaceFinalistCommand> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new SeriesId(Ulid.BogusString(faker)),
            faker.Random.Int(0, 50),
            new BowlerId(Ulid.BogusString(faker)),
            new BowlerId(Ulid.BogusString(faker))))];
    }

    public static IReadOnlyCollection<ReplaceFinalistCommand> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
