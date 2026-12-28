using Bogus;

using Neba.Api.Legacy.Tournaments;

namespace Neba.TestFactory.Legacy;

public static class LegacyMatchPlayHeaderRowFactory
{
    public static readonly DateTime ValidEnd = new(2026, 10, 4, 0, 0, 0, DateTimeKind.Unspecified);
    public const int ValidSinglesTournamentType = 0;
    public const int ValidFinalsFormat = 0;

    internal static LegacyMatchPlayHeaderRow Create(
        DateTime? end = null,
        int? singlesTournamentType = null,
        int? finalsFormat = null,
        int? teamSize = null)
        => new(
            end ?? ValidEnd,
            singlesTournamentType ?? ValidSinglesTournamentType,
            finalsFormat ?? ValidFinalsFormat,
            teamSize);

    internal static IReadOnlyCollection<LegacyMatchPlayHeaderRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            end: faker.Date.Between(ValidEnd.AddYears(-1), ValidEnd),
            finalsFormat: faker.Random.Int(0, 1)))];
    }
}
