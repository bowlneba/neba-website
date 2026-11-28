using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.MakeFinaleOfficial;

namespace Neba.TestFactory.Series;

public static class MakeFinaleOfficialInputFactory
{
    public const int ValidVersion = 3;

    public static MakeFinaleOfficialInput Create(
        int? version = null,
        IReadOnlyList<SeriesPayoutAmountInput>? amounts = null)
        => new()
        {
            Version = version ?? ValidVersion,
            Amounts = amounts,
        };

    internal static IReadOnlyCollection<MakeFinaleOfficialInput> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Random.Int(0, 50)))];
    }

    public static IReadOnlyCollection<MakeFinaleOfficialInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
