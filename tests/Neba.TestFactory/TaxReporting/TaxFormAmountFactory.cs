using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxFormAmountFactory
{
    public const decimal ValidAmount = 2_500m;

    public static TaxFormAmount Create(
        BowlerId? bowlerId = null, Name? name = null, decimal? amount = null, bool? hasSsnOnFile = null)
        => new(bowlerId ?? BowlerId.New(), name ?? NameFactory.Create(), YearlyEarningsTotalFactory.Create(amount ?? ValidAmount, 0m), hasSsnOnFile ?? true);

    public static IReadOnlyCollection<TaxFormAmount> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
            amount: faker.Finance.Amount(2_000m, 10_000m)))];
    }
}