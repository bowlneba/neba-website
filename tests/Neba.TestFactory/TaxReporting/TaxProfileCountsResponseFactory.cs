using Neba.Api.Contracts.TaxReporting.GetTaxProfileCounts;

namespace Neba.TestFactory.TaxReporting;

public static class TaxProfileCountsResponseFactory
{

    public static TaxProfileCountsResponse Create(
        int? differsFromSoftwareCount = null)
        => new()
        {
            DiffersFromSoftwareCount = differsFromSoftwareCount ?? 0
        };

    internal static IReadOnlyCollection<TaxProfileCountsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(faker.Random.Int(0, 20)))];
    }

    public static IReadOnlyCollection<TaxProfileCountsResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
