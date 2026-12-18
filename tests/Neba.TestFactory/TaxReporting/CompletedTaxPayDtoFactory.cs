using Neba.Api.Features.TaxReporting.MarkTaxPayComplete;

namespace Neba.TestFactory.TaxReporting;

internal static class CompletedTaxPayDtoFactory
{
    public static CompletedTaxPayDto Create(string? completedByName = null, DateTimeOffset? completedAtUtc = null)
        => new(
            completedByName ?? TaxPayYearFactory.ValidCompletedByName,
            completedAtUtc ?? TaxPayYearFactory.ValidCompletedAtUtc);

    public static IReadOnlyCollection<CompletedTaxPayDto> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Internet.Email(), TaxPayYearFactory.ValidCompletedAtUtc.AddDays(faker.Random.Int(0, 20))))];
    }
}