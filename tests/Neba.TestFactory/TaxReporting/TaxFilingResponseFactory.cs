using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxFiling;

namespace Neba.TestFactory.TaxReporting;

public static class TaxFilingResponseFactory
{
    public static TaxFilingResponse Create(string? filingId = null)
        => new()
        {
            FilingId = filingId ?? "01000000000000000000000004",
            Kind = TaxFilingKindValues.Prepare,
            State = TaxFilingStateValues.Completed,
            ReturnCount = 1,
            Returns = [TaxFilingResultResponseFactory.Create()],
        };

    public static IReadOnlyCollection<TaxFilingResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<TaxFilingResponse>().CustomInstantiator(f => Create(Ulid.BogusString(f)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
