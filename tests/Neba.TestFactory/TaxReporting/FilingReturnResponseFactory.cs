using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;

namespace Neba.TestFactory.TaxReporting;

public static class FilingReturnResponseFactory
{
    public static FilingReturnResponse Create(string? returnId = null, string? bowlerId = null, string? bowlerName = null, decimal? pay = null)
        => new()
        {
            ReturnId = returnId ?? "01000000000000000000000006",
            BowlerId = bowlerId ?? "01000000000000000000000001",
            BowlerName = bowlerName ?? "Smith, Pat",
            Status = TaxReturnStatusValues.Prepared,
            TotalAmount = 2_500m,
            Pay = pay ?? 0m,
            Delivery = DeliveryMethodValues.OnlineAccess,
            IsOutOfDate = false,
            OutOfDateReasons = [],
            NeedsCorrection = false,
            CanDiscard = true,
            CanOrderMail = false,
        };

    public static IReadOnlyCollection<FilingReturnResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<FilingReturnResponse>().CustomInstantiator(f => Create(Ulid.BogusString(f), Ulid.BogusString(f), $"{f.Name.LastName()}, {f.Name.FirstName()}"));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}