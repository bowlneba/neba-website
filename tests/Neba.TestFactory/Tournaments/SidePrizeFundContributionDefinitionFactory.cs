using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundContributionDefinitionFactory
{
    internal static SidePrizeFundContributionDefinition Create(SponsorId? sponsorId = null, decimal? amount = null)
        => new(sponsorId ?? SponsorId.New(), amount ?? 100m);

    internal static IReadOnlyCollection<SidePrizeFundContributionDefinition> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<SidePrizeFundContributionDefinition>()
            .CustomInstantiator(f => Create(SponsorId.New(), f.Random.Int(1, 20) * 50m));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
