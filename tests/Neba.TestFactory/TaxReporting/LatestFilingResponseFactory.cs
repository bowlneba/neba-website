using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;

namespace Neba.TestFactory.TaxReporting;

public static class LatestFilingResponseFactory
{
    public static LatestFilingResponse Create(string? filingId = null)
        => new()
        {
            FilingId = filingId ?? "01000000000000000000000004",
            Kind = TaxFilingKindValues.Prepare,
            State = TaxFilingStateValues.Completed,
        };

    public static IReadOnlyCollection<LatestFilingResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<LatestFilingResponse>().CustomInstantiator(f => Create(Ulid.BogusString(f)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
