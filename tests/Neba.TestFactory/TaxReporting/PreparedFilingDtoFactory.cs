using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class PreparedFilingDtoFactory
{
    public static PreparedFilingDto Create(TaxFilingId? filingId = null, int? returnCount = null)
        => new(filingId ?? new TaxFilingId(TaxFilingDtoFactory.ValidFilingId), returnCount ?? 1);

    public static IReadOnlyCollection<PreparedFilingDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<PreparedFilingDto>().CustomInstantiator(f => Create(TaxFilingId.New(), f.Random.Int(1, 50)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
