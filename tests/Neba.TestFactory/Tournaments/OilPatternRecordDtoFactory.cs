using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetOilPatternRecord;

namespace Neba.TestFactory.Tournaments;

public static class OilPatternRecordDtoFactory
{
    internal static OilPatternRecordDto Create(
        OilPatternId? id = null,
        string? name = null,
        int? length = null,
        decimal? volume = null,
        decimal? leftRatio = null,
        decimal? rightRatio = null,
        Guid? kegelId = null,
        string? lengthCategory = null,
        string? ratioCategory = null,
        uint? version = null,
        IReadOnlyCollection<OilPatternTournamentDto>? tournaments = null)
        => new()
        {
            Id = id ?? OilPatternId.New(),
            Name = name ?? OilPatternFactory.ValidName,
            Length = length ?? OilPatternFactory.ValidLength,
            Volume = volume ?? OilPatternFactory.ValidVolume,
            LeftRatio = leftRatio ?? OilPatternFactory.ValidLeftRatio,
            RightRatio = rightRatio ?? OilPatternFactory.ValidRightRatio,
            KegelId = kegelId,
            LengthCategory = lengthCategory ?? PatternLengthCategory.MediumPattern.Name,
            RatioCategory = ratioCategory ?? PatternRatioCategory.Sport.Name,
            Version = version ?? 1,
            Tournaments = tournaments ?? []
        };

    internal static IReadOnlyCollection<OilPatternRecordDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();

        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. OilPatternFactory.Bogus(count, faker).Select(pattern => Create(
            id: pattern.Id,
            name: pattern.Name,
            length: pattern.Length,
            volume: pattern.Volume,
            leftRatio: pattern.LeftRatio,
            rightRatio: pattern.RightRatio,
            kegelId: pattern.KegelId,
            lengthCategory: pattern.LengthCategory.Name,
            ratioCategory: pattern.RatioCategory.Name,
            version: faker.Random.UInt(1, 1000),
            tournaments: OilPatternTournamentDtoFactory.Bogus(2, faker.Random.Int())))];
    }
}
