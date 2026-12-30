namespace Neba.Website.Server.Tournaments.Portal.Reports;

/// <summary>One row of the Reports page.</summary>
public sealed record ReportViewModel
{
    /// <summary>The report's address segment, for example "cut-sheet".</summary>
    public required string Report { get; init; }

    /// <summary>For example "Cut Sheet".</summary>
    public required string Name { get; init; }

    /// <summary>What the report holds.</summary>
    public required string Description { get; init; }

    /// <summary>Why it cannot print, or null when it can.</summary>
    public string? CannotPrintReason { get; init; }

    /// <summary>"Projected", "Before roll call" or "Final"; null when it cannot print.</summary>
    public string? Version { get; init; }

    /// <summary>Things to check before handing the report out.</summary>
    public required IReadOnlyCollection<string> Warnings { get; init; }

    /// <summary>Whether a public copy may be saved or remade now.</summary>
    public bool CanSave { get; init; }

    /// <summary>When a public copy will be saved, or null when there is nothing to say.</summary>
    public string? SaveNote { get; init; }

    /// <summary>The saved public copy, or null when there is none.</summary>
    public SavedCopyViewModel? SavedCopy { get; init; }

    /// <summary>The rounds that can be printed one at a time; empty for a report that prints whole.</summary>
    public required IReadOnlyList<ReportRoundViewModel> Rounds { get; init; }
}

/// <summary>One round of recap sheets.</summary>
public sealed record ReportRoundViewModel
{
    /// <summary>The number that asks for this round.</summary>
    public required int Size { get; init; }

    /// <summary>For example "Round of 16".</summary>
    public required string Name { get; init; }

    /// <summary>For example "16 sheets, 3 not yet determined".</summary>
    public required string CountText { get; init; }

    /// <summary>Whether any sheet still waits on a name.</summary>
    public required bool HasUndetermined { get; init; }

    /// <summary>Whether every sheet still waits on a name.</summary>
    public required bool IsAllUndetermined { get; init; }
}

/// <summary>A saved public copy, as the page words it.</summary>
public sealed record SavedCopyViewModel
{
    /// <summary>The artifact that holds the file.</summary>
    public required string ArtifactId { get; init; }

    /// <summary>For example "Saved Aug 23, 2026 5:12 PM", in Eastern time.</summary>
    public required string SavedText { get; init; }

    /// <summary>What to say when the copy is older than the data, or null when it is not.</summary>
    public string? OutdatedText { get; init; }
}
