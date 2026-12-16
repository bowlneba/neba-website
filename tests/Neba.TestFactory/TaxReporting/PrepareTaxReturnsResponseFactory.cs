using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;

namespace Neba.TestFactory.TaxReporting;

public static class PrepareTaxReturnsResponseFactory
{
    public static PrepareTaxReturnsResponse Create(string? filingId = null, int returnCount = 1)
        => new() { FilingId = filingId ?? "01000000000000000000000004", ReturnCount = returnCount };

    public static IReadOnlyCollection<PrepareTaxReturnsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<PrepareTaxReturnsResponse>()
            .CustomInstantiator(f => Create(Ulid.BogusString(f), f.Random.Int(1, 40)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
