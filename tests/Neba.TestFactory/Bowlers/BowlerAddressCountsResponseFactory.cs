using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;

namespace Neba.TestFactory.Bowlers;

public static class BowlerAddressCountsResponseFactory
{
    public const int ValidUnverified = 120;
    public const int ValidNoAddress = 40;
    public const int ValidCannotBeVerified = 3;
    public const int ValidNotSent = 2;
    public const int ValidVerified = 2500;

    public static BowlerAddressCountsResponse Create(
        int? unverified = null,
        int? noAddress = null,
        int? cannotBeVerified = null,
        int? notSent = null,
        int? verified = null,
        int? all = null)
        => new()
        {
            Unverified = unverified ?? ValidUnverified,
            NoAddress = noAddress ?? ValidNoAddress,
            CannotBeVerified = cannotBeVerified ?? ValidCannotBeVerified,
            NotSent = notSent ?? ValidNotSent,
            Verified = verified ?? ValidVerified,
            All = all ?? ((unverified ?? ValidUnverified) + (noAddress ?? ValidNoAddress)
                + (cannotBeVerified ?? ValidCannotBeVerified) + (verified ?? ValidVerified))
        };

    internal static IReadOnlyCollection<BowlerAddressCountsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => Create(
            unverified: faker.Random.Int(0, 500),
            noAddress: faker.Random.Int(0, 200),
            cannotBeVerified: faker.Random.Int(0, 20),
            notSent: faker.Random.Int(0, 20),
            verified: faker.Random.Int(0, 5000)))];
    }

    public static IReadOnlyCollection<BowlerAddressCountsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}