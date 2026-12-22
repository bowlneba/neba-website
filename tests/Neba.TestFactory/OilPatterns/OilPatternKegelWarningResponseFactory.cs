using Neba.Api.Contracts.OilPatterns;

namespace Neba.TestFactory.OilPatterns;

public static class OilPatternKegelWarningResponseFactory
{
    public const string ValidKegelName = "Dead Man's Curve V2";

    public static OilPatternKegelWarningResponse Create(string? code = null, string? kegelName = null)
        => new()
        {
            Code = code ?? OilPatternKegelWarningCodes.NameMismatch,
            KegelName = kegelName ?? ValidKegelName
        };

    public static IReadOnlyCollection<OilPatternKegelWarningResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<OilPatternKegelWarningResponse>()
            .CustomInstantiator(f => new()
            {
                Code = OilPatternKegelWarningCodes.NameMismatch,
                KegelName = f.Random.Words(2)
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
