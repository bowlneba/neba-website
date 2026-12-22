using Neba.Api.Contracts.OilPatterns;

namespace Neba.TestFactory.OilPatterns;

public static class OilPatternInputFactory
{
    public const string ValidName = "Dragon";
    public const int ValidLength = 40;
    public const decimal ValidVolume = 24.5m;
    public const decimal ValidLeftRatio = 5.5m;
    public const decimal ValidRightRatio = 8.0m;

    public static OilPatternInput Create(
        string? name = null,
        int? length = null,
        decimal? volume = null,
        decimal? leftRatio = null,
        decimal? rightRatio = null,
        Guid? kegelId = null)
        => new()
        {
            Name = name ?? ValidName,
            Length = length ?? ValidLength,
            Volume = volume ?? ValidVolume,
            LeftRatio = leftRatio ?? ValidLeftRatio,
            RightRatio = rightRatio ?? ValidRightRatio,
            KegelId = kegelId
        };

    public static IReadOnlyCollection<OilPatternInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<OilPatternInput>()
            .CustomInstantiator(f => new()
            {
                Name = f.Random.Words(2),
                Length = f.Random.Int(30, 50),
                Volume = f.Finance.Amount(15, 35, 2),
                LeftRatio = f.Finance.Amount(1, 6, 2),
                RightRatio = f.Finance.Amount(1, 6, 2),
                KegelId = f.Random.Bool() ? f.Random.Guid() : null
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
