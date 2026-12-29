using Bogus;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.TestFactory.Tournaments;

public static class AddedTournamentArtifactResponseFactory
{
    public static AddedTournamentArtifactResponse Create(string? id = null)
        => new() { Id = id ?? TournamentArtifactIds.ValidArtifactId };

    public static IReadOnlyCollection<AddedTournamentArtifactResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(id: Ulid.BogusString(faker)))];
    }
}