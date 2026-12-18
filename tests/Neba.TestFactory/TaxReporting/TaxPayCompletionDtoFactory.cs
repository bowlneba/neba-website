using Neba.Api.Features.TaxReporting.GetTaxPay;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxPayCompletionDtoFactory
{
    public static TaxPayCompletionDto Create(string? completedByName = null, DateTimeOffset? completedAtUtc = null)
        => new(
            completedByName ?? TaxPayYearFactory.ValidCompletedByName,
            completedAtUtc ?? TaxPayYearFactory.ValidCompletedAtUtc);

    internal static IReadOnlyCollection<TaxPayCompletionDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Internet.Email(), TaxPayYearFactory.ValidCompletedAtUtc.AddDays(faker.Random.Int(0, 20))))];
    }

    public static IReadOnlyCollection<TaxPayCompletionDto> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}