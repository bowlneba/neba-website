using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.GetPrizeFund;

namespace Neba.TestFactory.Series;

internal static class SavedPayoutDtoFactory
{
    public const string ValidBowlerName = "Dave Smith";
    public const decimal ValidAmount = 500.00m;

    public static SavedPayoutDto Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        decimal? amount = null)
        => new(
            bowlerId ?? BowlerId.New(),
            bowlerName ?? ValidBowlerName,
            amount ?? ValidAmount);

    internal static IReadOnlyList<SavedPayoutDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new BowlerId(Ulid.BogusString(faker)),
            faker.Name.FullName(),
            faker.Finance.Amount(0, 2000, 2)))];
    }

    public static IReadOnlyList<SavedPayoutDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
