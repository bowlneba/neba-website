using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.CheckTin;

namespace Neba.TestFactory.TaxReporting;

public static class TinCheckResponseFactory
{
    public const int ValidTriesLeft = 2;

    public static TinCheckResponse Create(
        string? status = null,
        int? triesLeft = null,
        DateTimeOffset? canTryAgainAtUtc = null)
        => new()
        {
            Status = status ?? TinStatusValues.Pending,
            TriesLeft = triesLeft ?? ValidTriesLeft,
            CanTryAgainAtUtc = canTryAgainAtUtc
        };

    internal static IReadOnlyCollection<TinCheckResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            status: faker.PickRandom(TinStatusValues.Pending, TinStatusValues.Verified, TinStatusValues.Failed),
            triesLeft: faker.Random.Int(0, 3)))];
    }

    public static IReadOnlyCollection<TinCheckResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
