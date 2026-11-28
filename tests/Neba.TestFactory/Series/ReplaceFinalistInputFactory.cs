using Neba.Api.Contracts.Series.ReplaceFinalist;

namespace Neba.TestFactory.Series;

public static class ReplaceFinalistInputFactory
{
    public const int ValidVersion = 3;

    public static ReplaceFinalistInput Create(
        int? version = null,
        string? outgoingBowlerId = null,
        string? incomingBowlerId = null)
        => new()
        {
            Version = version ?? ValidVersion,
            OutgoingBowlerId = outgoingBowlerId ?? Ulid.NewUlid().ToString(),
            IncomingBowlerId = incomingBowlerId ?? Ulid.NewUlid().ToString(),
        };

    internal static IReadOnlyCollection<ReplaceFinalistInput> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Random.Int(0, 50),
            Ulid.BogusString(faker),
            Ulid.BogusString(faker)))];
    }

    public static IReadOnlyCollection<ReplaceFinalistInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
