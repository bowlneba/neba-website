using Neba.Api.Features.Series.GetPrizeFund;

namespace Neba.TestFactory.Series;

internal static class PrizeFundRowDtoFactory
{
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 500.00m;

    /// <summary>Position 1 with 500.00 and no payout.</summary>
    public static PrizeFundRowDto Create(
        int? position = null,
        decimal? amount = null,
        SavedPayoutDto? payout = null,
        bool omitAmount = false)
        => new(
            position ?? ValidPosition,
            omitAmount ? null : amount ?? ValidAmount,
            payout);

    internal static IReadOnlyList<PrizeFundRowDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(1, count).Select(position =>
        {
            var amount = faker.Finance.Amount(0, 2000, 2);

            return Create(position, amount, SavedPayoutDtoFactory.Bogus(1, faker).Single() with { Amount = amount });
        })];
    }

    public static IReadOnlyList<PrizeFundRowDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
