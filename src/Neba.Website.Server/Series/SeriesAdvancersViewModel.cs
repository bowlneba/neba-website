namespace Neba.Website.Server.Series;

/// <summary>Who advanced out of one settled Stage, for the public Series page.</summary>
/// <param name="Id">The Stage ID.</param>
/// <param name="Order">Position in the season, from 1.</param>
/// <param name="Kind">Qualifying, Survivor or Placement.</param>
/// <param name="Advancers">The bowlers who advanced.</param>
public sealed record StageAdvancersViewModel(string Id, int Order, string Kind, IReadOnlyList<AdvancerViewModel> Advancers);

/// <summary>A bowler who advanced out of a Stage.</summary>
/// <param name="BowlerId">The bowler.</param>
/// <param name="BowlerName">The bowler's name.</param>
/// <param name="Place">Place in the Stage's tournament; null for an added bowler or a Survivor Stage.</param>
/// <param name="BlockTotal">Survivor block total; null otherwise.</param>
/// <param name="Advanced">The bowler advanced. False for a cut Survivor bowler or one who had already advanced.</param>
/// <param name="AlreadyAdvancedFromOrder">The earlier Stage the bowler already advanced from; null otherwise.</param>
/// <param name="Position">Placement position; null on other Stages.</param>
/// <param name="Bowled">Whether a Placement bowler bowled the tournament; null on other Stages.</param>
/// <param name="IsFinalist">Whether a Placement bowler made the Finale; null when there is no Finale or on other Stages.</param>
/// <param name="Amount">The saved payout; null when none is saved or the finalist is hidden.</param>
public sealed record AdvancerViewModel(
    string BowlerId, string BowlerName, int? Place, int? BlockTotal, bool Advanced, int? AlreadyAdvancedFromOrder,
    int? Position = null, bool? Bowled = null, bool? IsFinalist = null, decimal? Amount = null);

/// <summary>The Official Bowler of the Year point list.</summary>
/// <param name="AsOf">The date the points were taken.</param>
/// <param name="Bowlers">Highest points first.</param>
public sealed record PublicPointsListViewModel(DateOnly AsOf, IReadOnlyList<PointsListBowlerViewModel> Bowlers);

/// <summary>A bowler who advanced on points.</summary>
public sealed record PointsListBowlerViewModel(string BowlerId, string BowlerName, int Points);

/// <summary>The Series Champion.</summary>
public sealed record SeriesChampionViewModel(string BowlerId, string BowlerName);

/// <summary>The prize amount for one Series Position.</summary>
public sealed record SeriesPrizeViewModel(int Position, decimal Amount);

/// <summary>The public read: each settled Stage, the Champion and the unpaid prize fund.</summary>
public sealed record SeriesAdvancersViewModel(IReadOnlyList<StageAdvancersViewModel> Stages, SeriesChampionViewModel? Champion)
{
    /// <summary>The Bowler of the Year point list, once Official.</summary>
    public PublicPointsListViewModel? PointsList { get; init; }

    /// <summary>The prize fund rows not yet paid; a position left out has no amount.</summary>
    public IReadOnlyList<SeriesPrizeViewModel> PrizeFund { get; init; } = [];

    /// <summary>The Placement Round's standings; empty until it is Official.</summary>
    public IReadOnlyList<SeriesStandingViewModel> Standings()
        => [.. Stages.Where(s => s.Kind == StageKinds.Placement)
            .SelectMany(s => s.Advancers)
            .Select(a => new SeriesStandingViewModel(
                a.BowlerId, a.BowlerName, a.Position, a.Amount, a.Place, a.Bowled, a.IsFinalist == true))];
}
/// <summary>One Stage on the public Series page: its tournament, what it advances, and its results once Official.</summary>
/// <param name="Id">The Stage ID.</param>
/// <param name="Order">Position in the season, from 1.</param>
/// <param name="Kind">Qualifying, Survivor or Placement.</param>
/// <param name="TournamentName">The Stage's tournament name.</param>
/// <param name="TournamentHref">Link to the tournament page.</param>
/// <param name="Meta">Dates, and team size when teams.</param>
/// <param name="Advancing">"Top 8", "40 advance"; the lead line.</param>
/// <param name="AdvancingNote">The second line ("(6 bowlers)"); null when there is none.</param>
/// <param name="Squad">"9:00 AM squad on 7/12"; null when the Stage has no squad.</param>
/// <param name="Results">The Stage's results; null until the Stage is Official.</param>
public sealed record PublicStageViewModel(
    string Id, int Order, string Kind, string TournamentName, string TournamentHref, string Meta,
    string Advancing, string? AdvancingNote, string? Squad, StageAdvancersViewModel? Results);