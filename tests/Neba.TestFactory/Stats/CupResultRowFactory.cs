using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Stats.Calculation;

namespace Neba.TestFactory.Stats;

internal static class CupResultRowFactory
{
    public const decimal ValidPayout = 100m;
    public static readonly DateOnly ValidCupEnd = new(2026, 6, 1);

    public static CupResultRow Create(
        BowlerId? bowlerId = null,
        decimal? payout = null,
        DateOnly? cupEnd = null)
        => new(
            bowlerId ?? BowlerId.New(),
            payout ?? ValidPayout,
            cupEnd ?? ValidCupEnd);

    public static IReadOnlyCollection<CupResultRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new CupResultRow(
                BowlerId.New(),
                faker.Random.Int(25, 500),
                new DateOnly(2026, faker.Random.Int(1, 11), faker.Random.Int(1, 28))))];
    }
}
