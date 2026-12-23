using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;

namespace Neba.TestFactory.OilPatterns;

public static class UpdatedOilPatternResponseFactory
{
    public static UpdatedOilPatternResponse Create(IReadOnlyCollection<OilPatternKegelWarningResponse>? warnings = null)
        => new() { Warnings = warnings ?? [] };

    public static IReadOnlyCollection<UpdatedOilPatternResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<UpdatedOilPatternResponse>()
            .CustomInstantiator(f => new()
            {
                Warnings = f.Random.Bool() ? [OilPatternKegelWarningResponseFactory.Create()] : []
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}