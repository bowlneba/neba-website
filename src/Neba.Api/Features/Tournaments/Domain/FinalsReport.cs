using Ardalis.SmartEnum;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A report the website prints for a tournament's finals.</summary>
public sealed class FinalsReport : SmartEnum<FinalsReport>
{
    /// <summary>Who made the finals, and how.</summary>
    public static readonly FinalsReport CutSheet = new("Cut Sheet", 1, "cut-sheet", isSaved: true);

    /// <summary>The match play bracket, or the eliminator's list.</summary>
    public static readonly FinalsReport Bracket = new("Match Play Bracket", 2, "bracket", isSaved: true);

    /// <summary>The sheets bowlers record their matches on.</summary>
    public static readonly FinalsReport FinalsRecapSheet =
        new("Finals Recap Sheet", 3, "finals-recap-sheet", isSaved: false);

    private FinalsReport(string name, int value, string segment, bool isSaved)
        : base(name, value)
    {
        Segment = segment;
        IsSaved = isSaved;
    }

    /// <summary>The report's part of an address.</summary>
    public string Segment { get; }

    /// <summary>Whether a public copy of it is kept.</summary>
    public bool IsSaved { get; }

    /// <summary>
    /// Whether a tournament in this status may keep a copy. A truncated one saves nothing by itself, but staff may.
    /// </summary>
    public static bool MaySaveFor(TournamentStatus status)
        => status == TournamentStatus.Completed || status == TournamentStatus.Truncated;

    /// <summary>The report at this address; null when there is none.</summary>
    public static FinalsReport? FromSegment(string? segment)
        => List.FirstOrDefault(report => string.Equals(report.Segment, segment, StringComparison.OrdinalIgnoreCase));
}