using Bogus;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class TournamentArtifactDetailsFactory
{
    public static TournamentArtifactDetails Create(
        string? name = null,
        ArtifactCategory? category = null,
        ArtifactAudience? audience = null,
        SquadId? squadId = null)
        => new()
        {
            Name = name ?? TournamentArtifactFactory.ValidName,
            Category = category ?? ArtifactCategory.Results,
            Audience = audience ?? ArtifactAudience.Public,
            SquadId = squadId
        };

    public static IReadOnlyCollection<TournamentArtifactDetails> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count)
            .Select(_ => Create(
                name: faker.Random.Words(3),
                category: faker.PickRandom<ArtifactCategory>(ArtifactCategory.List),
                audience: faker.PickRandom<ArtifactAudience>(ArtifactAudience.List)))];
    }
}