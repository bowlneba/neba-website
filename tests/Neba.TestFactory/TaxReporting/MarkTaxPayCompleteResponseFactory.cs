using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;

namespace Neba.TestFactory.TaxReporting;

public static class MarkTaxPayCompleteResponseFactory
{
    public const string ValidCompletedByName = "Dana Reyes";
    public static readonly DateTimeOffset ValidCompletedAtUtc = new(2027, 1, 10, 15, 0, 0, TimeSpan.Zero);

    public static MarkTaxPayCompleteResponse Create(string? completedByName = null, DateTimeOffset? completedAtUtc = null)
        => new()
        {
            CompletedByName = completedByName ?? ValidCompletedByName,
            CompletedAtUtc = completedAtUtc ?? ValidCompletedAtUtc,
        };

    public static IReadOnlyCollection<MarkTaxPayCompleteResponse> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            completedByName: faker.Name.FullName(),
            completedAtUtc: ValidCompletedAtUtc.AddHours(i)))];
    }
}
