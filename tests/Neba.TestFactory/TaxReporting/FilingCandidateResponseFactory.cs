using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;

namespace Neba.TestFactory.TaxReporting;

public static class FilingCandidateResponseFactory
{
    public static FilingCandidateResponse Create(string? bowlerId = null, string? bowlerName = null, decimal? totalAmount = null, decimal? pay = null)
        => new()
        {
            BowlerId = bowlerId ?? "01000000000000000000000001",
            BowlerName = bowlerName ?? "Smith, Pat",
            TournamentPrizeMoney = totalAmount ?? 2_500m,
            SeriesPayouts = 0m,
            Pay = pay ?? 0m,
            TotalAmount = totalAmount ?? 2_500m,
            TinStatus = TinStatusValues.Verified,
            MailingCheck = MailingCheckValues.Verified,
            Delivery = DeliveryMethodValues.OnlineAccess,
            NeedsReason = false,
            VerifyFirst = false,
            BlockReasons = [],
        };

    public static IReadOnlyCollection<FilingCandidateResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<FilingCandidateResponse>().CustomInstantiator(f => Create(Ulid.BogusString(f), $"{f.Name.LastName()}, {f.Name.FirstName()}", f.Random.Decimal(2000, 9000)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}