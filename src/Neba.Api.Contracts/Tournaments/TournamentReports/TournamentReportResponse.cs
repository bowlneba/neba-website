namespace Neba.Api.Contracts.Tournaments.TournamentReports;

/// <summary>One finals report: whether it can print and what is saved of it.</summary>
public sealed record TournamentReportResponse
{
    /// <summary>The report's part of an address.</summary>
    /// <example>cut-sheet</example>
    public required string Report { get; init; }

    /// <summary>The report's name.</summary>
    /// <example>Cut Sheet</example>
    public required string Name { get; init; }

    /// <summary>What the report holds.</summary>
    /// <example>Seeds, scores and winners on one page.</example>
    public required string Description { get; init; }

    /// <summary>Projected, Final or BeforeRollCall; null when it cannot print.</summary>
    /// <example>Final</example>
    public string? Version { get; init; }

    /// <summary>Why it cannot print; null when it can.</summary>
    /// <example>Every squad must be scored first.</example>
    public string? CannotPrintReason { get; init; }

    /// <summary>What staff should check.</summary>
    public required IReadOnlyCollection<string> Warnings { get; init; }

    /// <summary>Whether a public copy can be saved now.</summary>
    /// <example>true</example>
    public required bool CanSave { get; init; }

    /// <summary>When a copy will be saved; null when one can be saved now or never will be.</summary>
    /// <example>Saved when the tournament is completed.</example>
    public string? SaveNote { get; init; }

    /// <summary>The public copy, if there is one.</summary>
    public SavedReportResponse? SavedCopy { get; init; }

    /// <summary>The rounds recap sheets can be printed for; empty for the other reports.</summary>
    public required IReadOnlyCollection<ReportRoundResponse> Rounds { get; init; }
}
