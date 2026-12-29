using Bogus;

using Neba.Api.Features.Tournaments;

namespace Neba.TestFactory.Tournaments;

internal static class TournamentArtifactDtoFactory
{
    public static TournamentArtifactDto Create(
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
            Category = category ?? "Results",
            Audience = audience ?? "Public",
            ContentType = contentType ?? TournamentArtifactFactory.ValidContentType,
            SizeInBytes = sizeInBytes ?? 1024,
            SquadId = squadId,
            AddedAtUtc = addedAtUtc ?? TournamentArtifactFactory.ValidAddedAtUtc,
            AddedBy = addedBy ?? TournamentArtifactFactory.ValidAddedBy
        };

    public static IReadOnlyCollection<TournamentArtifactDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            id: Ulid.BogusString(faker),
            name: faker.Random.Words(3),
            audience: i % 2 == 0 ? "Public" : "StaffOnly",
            sizeInBytes: faker.Random.Long(1, 1_000_000)))];
    }
}
