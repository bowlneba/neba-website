using Neba.Api.Contracts.Series.GetPrizeFund;

namespace Neba.TestFactory.Series;

public static class PrizeFundResponseFactory
{
    public const int ValidVersion = 1;
    public const int ValidExpectedPositionCount = 8;

    public static PrizeFundResponse Create(
        int? version = null,
        int? expectedPositionCount = null,
        int? finalistCount = null,
        IReadOnlyList<PrizeFundRowResponse>? positions = null)
        => new()
        {
            Version = version ?? ValidVersion,
            ExpectedPositionCount = expectedPositionCount ?? ValidExpectedPositionCount,
            FinalistCount = finalistCount,
            Positions = positions ?? [PrizeFundRowResponseFactory.Create()],
        };

    internal static IReadOnlyList<PrizeFundResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Random.Int(0, 50),
            faker.Random.Int(8, 24),
            4,
            PrizeFundRowResponseFactory.Bogus(6, faker)))];
    }

    public static IReadOnlyList<PrizeFundResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
