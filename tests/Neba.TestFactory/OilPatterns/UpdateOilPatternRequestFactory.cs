using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;

namespace Neba.TestFactory.OilPatterns;

public static class UpdateOilPatternRequestFactory
{
    public const string ValidOilPatternId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E";
    public const uint ValidVersion = 731;

    public static UpdateOilPatternRequest Create(
        string? oilPatternId = null,
        uint? version = null,
        OilPatternInput? oilPattern = null)
        => new()
        {
            OilPatternId = oilPatternId ?? ValidOilPatternId,
            Version = version ?? ValidVersion,
            OilPattern = oilPattern ?? OilPatternInputFactory.Create()
        };

    public static IReadOnlyCollection<UpdateOilPatternRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();

        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. OilPatternInputFactory.Bogus(count, faker.Random.Int()).Select(input => Create(
            oilPatternId: Ulid.BogusString(faker),
            version: faker.Random.UInt(1, 1000),
            oilPattern: input))];
    }
}
