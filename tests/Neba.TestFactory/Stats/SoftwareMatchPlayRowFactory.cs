using Bogus;

using Neba.Api.Features.Stats.Calculation;

namespace Neba.TestFactory.Stats;

internal static class SoftwareMatchPlayRowFactory
{
    public const bool ValidIsRoundRobin = false;

    public static SoftwareMatchPlayRow Create(MatchPlayRow? row = null, bool? isRoundRobin = null)
        => new(row ?? MatchPlayRowFactory.Create(), isRoundRobin ?? ValidIsRoundRobin);

    public static IReadOnlyCollection<SoftwareMatchPlayRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. MatchPlayRowFactory.Bogus(count, seed).Select(row => new SoftwareMatchPlayRow(row, faker.Random.Bool()))];
    }
}