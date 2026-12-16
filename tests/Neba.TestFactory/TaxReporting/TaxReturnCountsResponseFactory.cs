using Neba.Api.Contracts.TaxReporting.GetTaxReturnCounts;

namespace Neba.TestFactory.TaxReporting;

public static class TaxReturnCountsResponseFactory
{
    public static TaxReturnCountsResponse Create(int rejectedCount = 0, int errorCount = 0, int changedCount = 0)
        => new() { RejectedCount = rejectedCount, ErrorCount = errorCount, ChangedCount = changedCount };

    public static IReadOnlyCollection<TaxReturnCountsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<TaxReturnCountsResponse>()
            .CustomInstantiator(f => Create(f.Random.Int(0, 5), f.Random.Int(0, 5), f.Random.Int(0, 5)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
