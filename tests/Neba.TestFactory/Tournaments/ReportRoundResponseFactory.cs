using Neba.Api.Contracts.Tournaments.TournamentReports;

namespace Neba.TestFactory.Tournaments;

public static class ReportRoundResponseFactory
{
    public const int ValidSize = 32;
    public const string ValidName = "Round of 32";
    public const int ValidSheetCount = 16;

    public static ReportRoundResponse Create(
        int? size = null, string? name = null, int? sheetCount = null, int? undeterminedCount = null)
        => new()
        {
            Size = size ?? ValidSize,
            Name = name ?? ValidName,
            SheetCount = sheetCount ?? ValidSheetCount,
            UndeterminedCount = undeterminedCount ?? 0
        };

    public static ReportRoundResponse Bogus(int? seed = null)
    {
        var faker = new Bogus.Faker { Random = new Bogus.Randomizer(seed ?? Environment.TickCount) };
        var size = faker.PickRandom(4, 8, 16, 32);

        return Create(size, "Round of " + size, size / 2, faker.Random.Int(0, size / 2));
    }
}
