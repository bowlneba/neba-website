using Neba.Api.Contracts.Series.GetPrizeFund;

namespace Neba.TestFactory.Series;

public static class SavedPayoutResponseFactory
{
    public const string ValidBowlerId = "01JBQ5Y7K3M9N2P4R6T8V0W4A1";
    public const string ValidBowlerName = "Dave Smith";
    public const decimal ValidAmount = 500.00m;

    public static SavedPayoutResponse Create(
        string? bowlerId = null,
        string? bowlerName = null,
        decimal? amount = null)
        => new()
        {
            BowlerId = bowlerId ?? ValidBowlerId,
            BowlerName = bowlerName ?? ValidBowlerName,
            Amount = amount ?? ValidAmount,
        };

    internal static IReadOnlyList<SavedPayoutResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            Ulid.BogusString(faker),
            faker.Name.FullName(),
            faker.Finance.Amount(0, 2000, 2)))];
    }

    public static IReadOnlyList<SavedPayoutResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
