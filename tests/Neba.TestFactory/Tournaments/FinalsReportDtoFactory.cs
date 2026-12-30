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
        IReadOnlyCollection<FinalsReportRoundDto>? rounds = null,
        string? cannotPrintReason = null,
        IReadOnlyCollection<string>? warnings = null,
        bool canSave = false,
        string? saveNote = null)
        => new()
        {
            Report = report ?? ValidReport,
            Name = name ?? ValidName,
            Description = "Who made the finals from each squad, the side cuts and at large.",
            Version = cannotPrintReason is null ? "Final" : null,
            CannotPrintReason = cannotPrintReason,
            Warnings = warnings ?? [],
            CanSave = canSave,
            SaveNote = saveNote,
            SavedCopy = savedCopy,
            Rounds = rounds ?? []
        };

    /// <summary>Takes turns: a saved copy that is out of date, a report that cannot print, and a recap sheet.</summary>
    internal static IReadOnlyCollection<FinalsReportDto> Bogus(int count, int? seed = null)
    {
        var faker = new Bogus.Faker { Random = new Bogus.Randomizer(seed ?? Environment.TickCount) };

        return [.. Enumerable.Range(0, count).Select(index => (index % 3) switch
        {
            0 => Create(
                savedCopy: FinalsReportSavedCopyDtoFactory.Create(
                    Ulid.BogusString(faker),
                    outdatedAtUtc: FinalsReportSavedCopyDtoFactory.ValidSavedAtUtc.AddHours(1)),
                warnings: ["A side cut could not be checked for one bowler."],
                canSave: true),
            1 => Create(
                "bracket",
                "Match Play Bracket",
                cannotPrintReason: "Every squad must be scored first.",
                saveNote: "Saved when the tournament is completed."),
            _ => Create("finals-recap-sheet", "Finals Recap Sheet", rounds: [new(32, "Round of 32", 16, 3)]),
        })];
    }
}