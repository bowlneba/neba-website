using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.MakeFinaleOfficial;

namespace Neba.TestFactory.Series;

internal static class MakeFinaleOfficialCommandFactory
{
    public const int ValidVersion = 3;

    public static MakeFinaleOfficialCommand Create(
        SeriesId? seriesId = null,
        int? version = null,
        IReadOnlyList<SeriesPayoutAmountDefinition>? amounts = null,
        IReadOnlyCollection<string>? callerPermissions = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            Version = version ?? ValidVersion,
            Amounts = amounts ?? [],
            CallerPermissions = callerPermissions ?? [],
        };

    internal static IReadOnlyCollection<MakeFinaleOfficialCommand> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new SeriesId(Ulid.BogusString(faker)),
            faker.Random.Int(0, 50)))];
    }

    public static IReadOnlyCollection<MakeFinaleOfficialCommand> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
