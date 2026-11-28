using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.EditPayouts;

namespace Neba.TestFactory.Series;

public static class EditPayoutsInputFactory
{
    public const int ValidVersion = 3;

    public static EditPayoutsInput Create(
        int? version = null,
        IReadOnlyList<SeriesPayoutAmountInput>? amounts = null)
        => new()
        {
            Version = version ?? ValidVersion,
            Amounts = amounts ?? [SeriesPayoutAmountInputFactory.Create()],
        };

    internal static IReadOnlyCollection<EditPayoutsInput> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Random.Int(0, 50),
            [.. SeriesPayoutAmountInputFactory.Bogus(3, faker)]))];
    }

    public static IReadOnlyCollection<EditPayoutsInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
