using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.CreateOilPattern;

namespace Neba.TestFactory.OilPatterns;

public static class CreatedOilPatternResponseFactory
{
    public static CreatedOilPatternResponse Create(
        string? oilPatternId = null,
        string? name = null,
        int? length = null,
        string? lengthCategory = null,
        string? ratioCategory = null,
        IReadOnlyCollection<OilPatternKegelWarningResponse>? warnings = null)
        => new()
        {
            OilPatternId = oilPatternId ?? "01J7ZK8X6ZQJ8V3F8N9T9C9R2E",
            Name = name ?? CreateOilPatternRequestFactory.ValidName,
            Length = length ?? CreateOilPatternRequestFactory.ValidLength,
            LengthCategory = lengthCategory ?? "Medium",
            RatioCategory = ratioCategory ?? "Challenge",
            Warnings = warnings ?? []
        };

    public static IReadOnlyCollection<CreatedOilPatternResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<CreatedOilPatternResponse>()
            .CustomInstantiator(f => new()
            {
                OilPatternId = Ulid.BogusString(f),
                Name = f.Random.Words(2),
                Length = f.Random.Int(30, 50),
                LengthCategory = f.PickRandom("Short", "Medium", "Long"),
                RatioCategory = f.PickRandom("Sport", "Challenge", "Recreation"),
                Warnings = []
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}