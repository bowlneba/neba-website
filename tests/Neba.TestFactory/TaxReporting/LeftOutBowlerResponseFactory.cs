using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;

namespace Neba.TestFactory.TaxReporting;

public static class LeftOutBowlerResponseFactory
{
    public static LeftOutBowlerResponse Create(string? bowlerId = null, string? bowlerName = null)
        => new()
        {
            BowlerId = bowlerId ?? "01000000000000000000000002",
            BowlerName = bowlerName ?? "Jones, Lee",
            TotalAmount = 2_100m,
            LeftOutReasons = [LeftOutReasonValues.Deceased],
        };

    public static IReadOnlyCollection<LeftOutBowlerResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<LeftOutBowlerResponse>().CustomInstantiator(f => Create(Ulid.BogusString(f), $"{f.Name.LastName()}, {f.Name.FirstName()}"));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
