using Bogus;

using Neba.Api.Features.Tournaments.PrintSquadScores;

namespace Neba.TestFactory.Tournaments;

public static class SquadScoreSheetFileDtoFactory
{
    public const string ValidFileName = "squad-scores-2027-01-09-0900.pdf";

    // "%PDF"
    public static readonly IReadOnlyList<byte> ValidContent = [0x25, 0x50, 0x44, 0x46];

    internal static SquadScoreSheetFileDto Create(byte[]? content = null, string? fileName = null)
        => new(content ?? [.. ValidContent], fileName ?? ValidFileName);

    internal static IReadOnlyCollection<SquadScoreSheetFileDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            content: faker.Random.Bytes(16),
            fileName: faker.System.FileName("pdf")))];
    }
}