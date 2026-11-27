using Neba.Api.Contracts.Series.GetPrizeFund;

namespace Neba.TestFactory.Series;

public static class PrizeFundRowResponseFactory
{
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 500.00m;

    /// <summary>Position 1 with 500.00 and no payout.</summary>
    public static PrizeFundRowResponse Create(
        int? position = null,
        decimal? amount = null,
        SavedPayoutResponse? payout = null,
        bool omitAmount = false)
        => new()
        {
            Position = position ?? ValidPosition,
            Amount = omitAmount ? null : amount ?? ValidAmount,
            Payout = payout,
        };

    internal static IReadOnlyList<PrizeFundRowResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(1, count).Select(position =>
        {
            var amount = faker.Finance.Amount(0, 2000, 2);

            return Create(position, amount, SavedPayoutResponseFactory.Bogus(1, faker).Single() with { Amount = amount });
        })];
    }

    public static IReadOnlyList<PrizeFundRowResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
