using Neba.Api.Features.Series.GetPrizeFund;

namespace Neba.TestFactory.Series;

internal static class PrizeFundDtoFactory
{
    public const int ValidVersion = 1;
    public const int ValidExpectedPositionCount = 8;

    public static PrizeFundDto Create(
        int? version = null,
        int? expectedPositionCount = null,
        int? finalistCount = null,
        IReadOnlyList<PrizeFundRowDto>? positions = null)
        => new(
            version ?? ValidVersion,
            expectedPositionCount ?? ValidExpectedPositionCount,
            finalistCount,
            positions ?? []);

    internal static IReadOnlyList<PrizeFundDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Random.Int(0, 50),
            faker.Random.Int(8, 24),
            4,
            PrizeFundRowDtoFactory.Bogus(6, faker)))];
    }

    public static IReadOnlyList<PrizeFundDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
