using Neba.Api.Contracts.Series.EditPrizeFund;

namespace Neba.TestFactory.Series;

public static class EditPrizeFundInputFactory
{
    public const int ValidVersion = 3;

    public static EditPrizeFundInput Create(
        int? version = null,
        IReadOnlyList<SeriesPrizeInput>? amounts = null)
        => new()
        {
            Version = version ?? ValidVersion,
            Amounts = amounts ?? [SeriesPrizeInputFactory.Create()],
        };

    internal static IReadOnlyCollection<EditPrizeFundInput> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Random.Int(0, 50),
            [.. SeriesPrizeInputFactory.Bogus(3, faker)]))];
    }

    public static IReadOnlyCollection<EditPrizeFundInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
