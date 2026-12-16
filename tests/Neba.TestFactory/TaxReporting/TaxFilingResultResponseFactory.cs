using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxFiling;

namespace Neba.TestFactory.TaxReporting;

public static class TaxFilingResultResponseFactory
{
    public static TaxFilingResultResponse Create(string? returnId = null, string? bowlerId = null, string? bowlerName = null)
        => new()
        {
            ReturnId = returnId ?? "01000000000000000000000006",
            BowlerId = bowlerId ?? "01000000000000000000000001",
            BowlerName = bowlerName ?? "Smith, Pat",
            Status = TaxReturnStatusValues.Prepared,
        };

    public static IReadOnlyCollection<TaxFilingResultResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<TaxFilingResultResponse>().CustomInstantiator(f => Create(Ulid.BogusString(f), Ulid.BogusString(f), $"{f.Name.LastName()}, {f.Name.FirstName()}"));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
