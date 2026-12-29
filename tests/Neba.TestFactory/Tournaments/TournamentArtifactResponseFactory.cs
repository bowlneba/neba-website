using Bogus;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.TestFactory.Tournaments;

public static class TournamentArtifactResponseFactory
{
    public static TournamentArtifactResponse Create(
        string? id = null,
        string? name = null,
        string? category = null,
        string? audience = null,
        string? contentType = null,
        long? sizeInBytes = null,
        string? squadId = null,
        DateTimeOffset? addedAtUtc = null,
        string? addedBy = null)
        => new()
        {
            Id = id ?? TournamentArtifactIds.ValidArtifactId,
            Name = name ?? TournamentArtifactFactory.ValidName,
            Category = category ?? ArtifactCategoryNames.Results,
            Audience = audience ?? ArtifactAudienceNames.Public,
            ContentType = contentType ?? TournamentArtifactFactory.ValidContentType,
            SizeInBytes = sizeInBytes ?? 319_488,
            SquadId = squadId,
            AddedAtUtc = addedAtUtc ?? TournamentArtifactFactory.ValidAddedAtUtc,
            AddedBy = addedBy
        };

    public static IReadOnlyCollection<TournamentArtifactResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count)
            .Select(_ => Create(id: Ulid.BogusString(faker), name: faker.Random.Words(3)))];
    }
}
