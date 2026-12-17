using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;

namespace Neba.TestFactory.TaxReporting;

internal static class QueuedFilingDtoFactory
{
    public static QueuedFilingDto Create(TaxFilingId? filingId = null)
        => new(filingId ?? new TaxFilingId(TaxFilingDtoFactory.ValidFilingId));

    public static IReadOnlyCollection<QueuedFilingDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<QueuedFilingDto>().CustomInstantiator(f => Create(TaxFilingId.New()));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}