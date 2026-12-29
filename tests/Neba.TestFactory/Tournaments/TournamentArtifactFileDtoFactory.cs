using Bogus;

using Neba.Api.Features.Tournaments.DownloadTournamentArtifact;

namespace Neba.TestFactory.Tournaments;

internal static class TournamentArtifactFileDtoFactory
{
    public const string ValidFileName = "Cut sheet.pdf";

    public static TournamentArtifactFileDto Create(
        byte[]? content = null,
        string? contentType = null,
        string? fileName = null)
    {
        var bytes = content ?? [1, 2, 3];

        return new(
            new MemoryStream(bytes),
            bytes.Length,
            contentType ?? TournamentArtifactFactory.ValidContentType,
            fileName ?? ValidFileName);
    }

    public static IReadOnlyCollection<TournamentArtifactFileDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count)
            .Select(_ => Create(content: faker.Random.Bytes(8), fileName: faker.System.FileName("pdf")))];
    }
}