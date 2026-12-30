using Neba.Api.Contracts.Tournaments.TournamentReports;

namespace Neba.TestFactory.Tournaments;

public static class TournamentReportResponseFactory
{
    public const string ValidReport = "cut-sheet";
    public const string ValidName = "Cut Sheet";
    public const string ValidDescription = "Who made the finals from each squad, the side cuts and at large.";
    public const string ValidVersion = "Final";

    /// <summary>A report that can print. Pass a reason to get one that cannot.</summary>
    public static TournamentReportResponse Create(
        string? report = null,
        string? name = null,
        string? description = null,
        string? version = null,
        string? cannotPrintReason = null,
        IReadOnlyCollection<string>? warnings = null,
        bool canSave = false,
        string? saveNote = null,
        SavedReportResponse? savedCopy = null,
        IReadOnlyCollection<ReportRoundResponse>? rounds = null)
        => new()
        {
            Report = report ?? ValidReport,
            Name = name ?? ValidName,
            Description = description ?? ValidDescription,
            Version = cannotPrintReason is null ? version ?? ValidVersion : null,
            CannotPrintReason = cannotPrintReason,
            Warnings = warnings ?? [],
            CanSave = canSave,
            SaveNote = saveNote,
            SavedCopy = savedCopy,
            Rounds = rounds ?? []
        };

    /// <summary>The three reports, as a completed tournament lists them.</summary>
    public static IReadOnlyCollection<TournamentReportResponse> Bogus(int? seed = null)
        =>
        [
            Create(savedCopy: SavedReportResponseFactory.Bogus(seed)),
            Create("bracket", "Match Play Bracket", canSave: true),
            Create("finals-recap-sheet", "Finals Recap Sheet", rounds: [ReportRoundResponseFactory.Bogus(seed)]),
        ];
}
