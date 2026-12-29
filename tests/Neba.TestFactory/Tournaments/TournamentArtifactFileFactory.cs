using Bogus;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

namespace Neba.TestFactory.Tournaments;

public static class TournamentArtifactFileFactory
{
    public const long ValidSizeInBytes = 1024;

    public static TournamentArtifactFile Create(
        string? container = null,
        string? path = null,
        string? contentType = null,
        long? sizeInBytes = null)
        => new()
        {
            Container = container ?? TournamentArtifactFactory.ValidContainer,
            Path = path ?? TournamentArtifactFactory.ValidPath,
            ContentType = contentType ?? TournamentArtifactFactory.ValidContentType,
            SizeInBytes = sizeInBytes ?? ValidSizeInBytes
        };

    public static IReadOnlyCollection<TournamentArtifactFile> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count)
            .Select(_ => Create(
                path: $"uploads/tournaments/artifacts/{faker.Random.Guid()}.pdf",
                sizeInBytes: faker.Random.Long(1, 1_000_000)))];
    }
}