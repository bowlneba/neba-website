using Neba.Api.Contracts.TaxReporting.CheckAllUnverifiedTins;

namespace Neba.TestFactory.TaxReporting;

public static class CheckAllUnverifiedTinsResponseFactory
{

    public static CheckAllUnverifiedTinsResponse Create(
        int? queuedCount = null)
        => new()
        {
            QueuedCount = queuedCount ?? 1
        };

    internal static IReadOnlyCollection<CheckAllUnverifiedTinsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(faker.Random.Int(0, 200)))];
    }

    public static IReadOnlyCollection<CheckAllUnverifiedTinsResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
