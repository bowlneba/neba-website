namespace Neba.Website.Server.Series;

/// <summary>A tournament the Stage grid can pick.</summary>
/// <param name="Id">The tournament ID.</param>
/// <param name="Label">The picker text, such as "Sat 7/12 · Name".</param>
/// <param name="StartDate">The tournament's first day.</param>
/// <param name="EndDate">The tournament's last day.</param>
/// <param name="TeamSize">Bowlers per team; 1 for singles.</param>
public sealed record SeriesTournamentOption(
    string Id, string Label, DateOnly StartDate, DateOnly EndDate, int TeamSize);

/// <summary>The season's tournaments the Series editor offers.</summary>
/// <param name="Options">For the Stage grid.</param>
/// <param name="HeldElsewhere">How many tournaments another Series holds, for the grid's note.</param>
/// <param name="StatsEligible">Every tournament that could date the point list, before the Stage dates narrow them.</param>
public sealed record SeriesTournamentOptions(
    IReadOnlyList<SeriesTournamentOption> Options,
    int HeldElsewhere,
    IReadOnlyList<SeriesTournamentOption> StatsEligible);
