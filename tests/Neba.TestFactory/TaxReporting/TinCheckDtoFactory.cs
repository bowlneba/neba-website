using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting.CheckTin;

namespace Neba.TestFactory.TaxReporting;

internal static class TinCheckDtoFactory
{
    public const int ValidTriesLeft = 2;

    public static TinCheckDto Create(string? status = null, int? triesLeft = null, DateTimeOffset? canTryAgainAtUtc = null)
        => new()
        {
            Status = status ?? TinStatusValues.Pending,
            TriesLeft = triesLeft ?? ValidTriesLeft,
            CanTryAgainAtUtc = canTryAgainAtUtc
        };

    internal static IReadOnlyCollection<TinCheckDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            status: faker.PickRandom<string>(TinStatusValues.All), triesLeft: faker.Random.Int(0, 3)))];
    }

    public static IReadOnlyCollection<TinCheckDto> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
