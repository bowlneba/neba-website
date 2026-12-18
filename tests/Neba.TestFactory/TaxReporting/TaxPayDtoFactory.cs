using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetTaxPay;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxPayDtoFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThreshold = 2_000m;

    public static TaxPayDto Create(
        int? year = null,
        decimal? threshold = null,
        TaxPayCompletionDto? completion = null,
        IReadOnlyList<TaxPayAmountDto>? amounts = null)
    {
        var rows = amounts ?? [TaxPayAmountDtoFactory.Create()];

        return new TaxPayDto
        {
            Year = year ?? ValidYear,
            Threshold = threshold ?? ValidThreshold,
            Completion = completion,
            HasMarkedAmounts = rows.Any(amount => amount.IsCountChanged),
            Amounts = rows
        };
    }

    public static IReadOnlyCollection<TaxPayDto> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(index => Create(
            year: ValidYear + index,
            completion: new TaxPayCompletionDto(
                faker.Internet.Email(),
                TaxPayYearFactory.ValidCompletedAtUtc.AddDays(faker.Random.Int(0, 20))),
            amounts: [.. TaxPayAmountDtoFactory.Bogus(3, faker)]))];
    }
}
