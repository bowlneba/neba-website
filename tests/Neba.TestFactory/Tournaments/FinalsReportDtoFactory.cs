using Neba.Api.Features.Tournaments.ListFinalsReports;

namespace Neba.TestFactory.Tournaments;

public static class FinalsReportDtoFactory
{
    public const string ValidReport = "cut-sheet";
    public const string ValidName = "Cut Sheet";

    internal static FinalsReportDto Create(
        string? report = null,
        string? name = null,
        SavedFinalsReportDto? savedCopy = null,
        IReadOnlyCollection<FinalsReportRoundDto>? rounds = null)
        => new()
        {
            Report = report ?? ValidReport,
            Name = name ?? ValidName,
            Description = "Who made the finals from each squad, the side cuts and at large.",
            Version = "Final",
            CannotPrintReason = null,
            Warnings = [],
            CanSave = false,
            SaveNote = null,
            SavedCopy = savedCopy,
            Rounds = rounds ?? []
        };

    internal static IReadOnlyCollection<FinalsReportDto> Bogus(int? seed = null)
    {
        var faker = new Bogus.Faker { Random = new Bogus.Randomizer(seed ?? Environment.TickCount) };
        var saved = new SavedFinalsReportDto(
            Ulid.BogusString(faker), new DateTimeOffset(2027, 7, 11, 22, 40, 0, TimeSpan.Zero), null);

        return
        [
            Create(savedCopy: saved),
            Create("finals-recap-sheet", "Finals Recap Sheet", rounds: [new(32, "Round of 32", 16, 3)]),
        ];
    }
}
