using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;

namespace Neba.TestFactory.OilPatterns;

public static class OilPatternRecordResponseFactory
{
    public const uint ValidVersion = 731;

    public static OilPatternRecordResponse Create(
        string? oilPatternId = null,
        string? name = null,
        int? length = null,
        decimal? volume = null,
        decimal? leftRatio = null,
        decimal? rightRatio = null,
        Guid? kegelId = null,
        string? lengthCategory = null,
        string? ratioCategory = null,
        uint? version = null,
        IReadOnlyCollection<OilPatternTournamentResponse>? tournaments = null)
        => new()
        {
            OilPatternId = oilPatternId ?? "01J7ZK8X6ZQJ8V3F8N9T9C9R2E",
            Name = name ?? CreateOilPatternRequestFactory.ValidName,
            Length = length ?? CreateOilPatternRequestFactory.ValidLength,
            Volume = volume ?? CreateOilPatternRequestFactory.ValidVolume,
            LeftRatio = leftRatio ?? CreateOilPatternRequestFactory.ValidLeftRatio,
            RightRatio = rightRatio ?? CreateOilPatternRequestFactory.ValidRightRatio,
            KegelId = kegelId,
            LengthCategory = lengthCategory ?? "Medium",
            RatioCategory = ratioCategory ?? "Challenge",
            Version = version ?? ValidVersion,
            Tournaments = tournaments ?? []
        };

    public static IReadOnlyCollection<OilPatternRecordResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<OilPatternRecordResponse>()
            .CustomInstantiator(f => new()
            {
                OilPatternId = Ulid.BogusString(f),
                Name = f.Random.Words(2),
                Length = f.Random.Int(30, 50),
                Volume = Math.Round(f.Random.Decimal(15, 35), 1),
                LeftRatio = Math.Round(f.Random.Decimal(1, 6), 1),
                RightRatio = Math.Round(f.Random.Decimal(1, 6), 1),
                KegelId = f.Random.Bool() ? f.Random.Guid() : null,
                LengthCategory = f.PickRandom("Short", "Medium", "Long"),
                RatioCategory = f.PickRandom("Sport", "Challenge", "Recreation"),
                Version = f.Random.UInt(1),
                Tournaments = []
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
