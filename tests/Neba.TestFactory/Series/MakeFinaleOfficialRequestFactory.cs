using Neba.Api.Contracts.Series.MakeFinaleOfficial;

namespace Neba.TestFactory.Series;

public static class MakeFinaleOfficialRequestFactory
{
    public static MakeFinaleOfficialRequest Create(
        string? id = null,
        MakeFinaleOfficialInput? official = null)
        => new()
        {
            Id = id ?? Ulid.NewUlid().ToString(),
            Official = official ?? MakeFinaleOfficialInputFactory.Create(),
        };

    internal static IReadOnlyCollection<MakeFinaleOfficialRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            Ulid.BogusString(faker),
            MakeFinaleOfficialInputFactory.Bogus(1, faker).Single()))];
    }

    public static IReadOnlyCollection<MakeFinaleOfficialRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
