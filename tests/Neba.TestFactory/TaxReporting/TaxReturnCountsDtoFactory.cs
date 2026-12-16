using Neba.Api.Features.TaxReporting.GetTaxReturnCounts;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxReturnCountsDtoFactory
{
    public static TaxReturnCountsDto Create(int rejected = 1, int error = 2, int changed = 3)
        => new(rejected, error, changed);

    public static IReadOnlyCollection<TaxReturnCountsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<TaxReturnCountsDto>()
            .CustomInstantiator(f => Create(f.Random.Int(0, 5), f.Random.Int(0, 5), f.Random.Int(0, 5)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
