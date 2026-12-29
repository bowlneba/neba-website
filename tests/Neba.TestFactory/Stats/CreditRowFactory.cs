using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Stats.Calculation;

namespace Neba.TestFactory.Stats;

internal static class CreditRowFactory
{
    public const decimal ValidAmount = 25m;

    public static CreditRow Create(
        BowlerId? bowlerId = null,
        decimal? amount = null)
        => new(
            bowlerId ?? BowlerId.New(),
            amount ?? ValidAmount);

    public static IReadOnlyCollection<CreditRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new CreditRow(
                BowlerId.New(),
                faker.Random.Int(5, 100)))];
    }
}
