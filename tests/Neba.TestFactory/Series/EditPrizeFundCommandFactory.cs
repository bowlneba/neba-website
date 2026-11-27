using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.EditPrizeFund;

namespace Neba.TestFactory.Series;

internal static class EditPrizeFundCommandFactory
{
    public const int ValidVersion = 3;

    public static EditPrizeFundCommand Create(
        SeriesId? seriesId = null,
        int? version = null,
        IReadOnlyList<SeriesPrizeDefinition>? amounts = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            Version = version ?? ValidVersion,
            Amounts = amounts ?? [SeriesPrizeDefinitionFactory.Create()],
        };

    internal static IReadOnlyCollection<EditPrizeFundCommand> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new SeriesId(Ulid.BogusString(faker)),
            faker.Random.Int(0, 50),
            [.. SeriesPrizeDefinitionFactory.Bogus(3, faker)]))];
    }

    public static IReadOnlyCollection<EditPrizeFundCommand> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
