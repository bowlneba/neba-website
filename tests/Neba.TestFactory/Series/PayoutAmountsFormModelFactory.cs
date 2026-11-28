using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class PayoutAmountsFormModelFactory
{
    public const decimal ValidAmount = 500.00m;

    /// <summary>One line for position 5, starting from a prize amount of 500.00.</summary>
    internal static PayoutAmountsFormModel Create(
        IReadOnlyList<PayoutAmountRowModel>? rows = null)
        => new()
        {
            Rows = rows ?? [Row()],
        };

    internal static PayoutAmountRowModel Row(
        int position = 5,
        string bowlerName = "Dave Smith",
        decimal? prizeAmount = ValidAmount,
        decimal? baseAmount = ValidAmount,
        string? text = null)
        => new()
        {
            Position = position,
            BowlerName = bowlerName,
            PrizeAmount = prizeAmount,
            BaseAmount = baseAmount,
            Text = text ?? PayoutAmountText.Format(baseAmount),
        };

    internal static IReadOnlyList<PayoutAmountsFormModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(1, count).Select(index => Create([Row(index, faker.Name.FullName())]))];
    }
}
