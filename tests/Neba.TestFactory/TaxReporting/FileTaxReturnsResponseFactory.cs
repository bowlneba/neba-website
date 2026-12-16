using Neba.Api.Contracts.TaxReporting.FileTaxReturns;

namespace Neba.TestFactory.TaxReporting;

public static class FileTaxReturnsResponseFactory
{
    public static FileTaxReturnsResponse Create(string? filingId = null)
        => new() { FilingId = filingId ?? "01000000000000000000000005" };

    public static IReadOnlyCollection<FileTaxReturnsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<FileTaxReturnsResponse>().CustomInstantiator(f => Create(Ulid.BogusString(f)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
