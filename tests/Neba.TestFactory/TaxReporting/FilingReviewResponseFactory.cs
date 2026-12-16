using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;

namespace Neba.TestFactory.TaxReporting;

public static class FilingReviewResponseFactory
{
    public static FilingReviewResponse Create(int? taxYear = null)
        => new()
        {
            TaxYear = taxYear ?? 2026,
            Form = TaxFormValues.Misc1099,
            SendBy = new DateOnly((taxYear ?? 2026) + 1, 1, 31),
            IrsDeadline = new DateOnly((taxYear ?? 2026) + 1, 3, 31),
            AutomaticMailOn = new DateOnly((taxYear ?? 2026) + 1, 1, 25),
            IsReady = true,
            IsPrepareOpen = true,
            Candidates = [],
            Blocked = [],
            LeftOut = [],
            Returns = [],
        };

    public static IReadOnlyCollection<FilingReviewResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<FilingReviewResponse>().CustomInstantiator(f => Create(f.Date.Past().Year));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
