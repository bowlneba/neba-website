using Neba.Api.Contracts.Series.ReplaceFinalist;

namespace Neba.TestFactory.Series;

public static class ReplaceFinalistRequestFactory
{
    public static ReplaceFinalistRequest Create(
        string? id = null,
        ReplaceFinalistInput? replacement = null)
        => new()
        {
            Id = id ?? Ulid.NewUlid().ToString(),
            Replacement = replacement ?? ReplaceFinalistInputFactory.Create(),
        };

    internal static IReadOnlyCollection<ReplaceFinalistRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            Ulid.BogusString(faker),
            ReplaceFinalistInputFactory.Bogus(1, faker).Single()))];
    }

    public static IReadOnlyCollection<ReplaceFinalistRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
