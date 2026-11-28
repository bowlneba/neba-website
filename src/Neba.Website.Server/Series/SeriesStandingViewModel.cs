namespace Neba.Website.Server.Series;

/// <summary>One standings row. A null Position is a finalist still "In the Finale".</summary>
public sealed record SeriesStandingViewModel(
    string BowlerId, string BowlerName, int? Position, decimal? Amount, int? TournamentPlace, bool? Bowled, bool IsFinalist);

/// <summary>A collapsible group of standings rows.</summary>
internal sealed record SeriesStandingsGroup(
    string Key, string Title, string Note, string Sum, IReadOnlyList<SeriesStandingViewModel> Rows)
{
    public const string AllKey = "all";
    public const string FinaleKey = "fin";
    public const string BelowKey = "below";
}
