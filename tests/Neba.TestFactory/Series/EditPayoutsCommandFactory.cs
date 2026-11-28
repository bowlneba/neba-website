using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.EditPayouts;

namespace Neba.TestFactory.Series;

internal static class EditPayoutsCommandFactory
{
    public const int ValidVersion = 3;

    public static EditPayoutsCommand Create(
        SeriesId? seriesId = null,
        int? version = null,
        IReadOnlyList<SeriesPayoutAmountDefinition>? amounts = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            Version = version ?? ValidVersion,
            Amounts = amounts ?? [SeriesPayoutAmountDefinitionFactory.Create()],
        };

    internal static IReadOnlyCollection<EditPayoutsCommand> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new SeriesId(Ulid.BogusString(faker)),
            faker.Random.Int(0, 50),
            [.. SeriesPayoutAmountDefinitionFactory.Bogus(3, faker)]))];
    }

    public static IReadOnlyCollection<EditPayoutsCommand> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
