namespace Neba.Website.Server.Series;

/// <summary>What the signed-in user may do in the advancement section.</summary>
/// <param name="CanView">Holds Series.EditSeries, Series.MakeStageOfficial or Series.ManageFinale, so sees the season rail.</param>
/// <param name="CanEdit">Holds Series.EditSeries: Recompute and Pick squad.</param>
/// <param name="CanManage">Holds Series.ManageAdvancement: overrides.</param>
/// <param name="CanMakeOfficial">Holds Series.MakeStageOfficial.</param>
/// <param name="CanManageFinale">Holds Series.ManageFinale: replacement and finishing order.</param>
/// <param name="CanManagePayouts">Holds Series.ManagePayouts: prize fund and payout amounts.</param>
internal readonly record struct AdvancementAccess(
    bool CanView, bool CanEdit, bool CanManage, bool CanMakeOfficial, bool CanManageFinale = false, bool CanManagePayouts = false);

/// <summary>The advancement read, shaped for the page.</summary>
internal sealed record SeriesAdvancementViewModel
{
    public required int Version { get; init; }

    /// <summary>The Bowler of the Year point list; null when the Series has no Qualifying tournament.</summary>
    public PointsListViewModel? PointsList { get; init; }

    public required int TargetField { get; init; }
    public required IReadOnlyList<StageAdvancementViewModel> Stages { get; init; }
    public required IReadOnlyList<PositionViewModel> Positions { get; init; }

    /// <summary>True when any position has a Finalist flag, so the Series has a Finale.</summary>
    public bool HasFinalists => Positions.Any(p => p.IsFinalist is not null);

    public StageAdvancementViewModel? StageById(string stageId)
        => Stages.FirstOrDefault(s => s.Id == stageId);

    /// <summary>The order of the last Qualifying Stage; the point list follows it. Zero with none.</summary>
    public int LastQualifyingOrder => Stages.Where(s => s.Kind == StageKinds.Qualifying).Select(s => s.Order).DefaultIfEmpty(0).Max();

    /// <summary>True when a recompute from <paramref name="order"/> would reset an Official point list.</summary>
    public bool ResetsPointsList(int order) => order <= LastQualifyingOrder && PointsList?.Status == StageStatuses.Official;

    /// <summary>The Official Stages a recompute from <paramref name="order"/> would reset.</summary>
    public IReadOnlyList<int> OfficialOrdersFrom(int order)
        => [.. Stages.Where(s => s.Order >= order && s.Status == StageStatuses.Official).Select(s => s.Order)];

    /// <summary>Result rows an Add override can take: not in the Series field, and no override on that Stage.</summary>
    public IReadOnlyList<StageResultViewModel> AddCandidates(string stageId, IReadOnlyList<StageResultViewModel> results)
    {
        var taken = Stages.SelectMany(s => s.Entries).Select(e => e.BowlerId).ToHashSet(StringComparer.Ordinal);
        taken.UnionWith(PointsList?.Entries.Select(e => e.BowlerId) ?? []);
        if (StageById(stageId) is { } stage)
        {
            taken.UnionWith(stage.Overrides.Select(o => o.BowlerId));
        }

        return [.. results.Where(r => !taken.Contains(r.BowlerId))];
    }

    /// <summary>Search results an add to the point list can take: not in the Series field, and no override on the list.</summary>
    public IReadOnlyList<StageResultViewModel> PointsListCandidates(IReadOnlyList<StageResultViewModel> found)
    {
        var taken = Stages.SelectMany(s => s.Entries).Select(e => e.BowlerId).ToHashSet(StringComparer.Ordinal);
        taken.UnionWith(PointsList?.Entries.Select(e => e.BowlerId) ?? []);
        taken.UnionWith(PointsList?.Overrides.Select(o => o.BowlerId) ?? []);

        return [.. found.Where(r => !taken.Contains(r.BowlerId))];
    }

    public AdvancementFinaleViewModel? Finale { get; init; }

    public StageAdvancementViewModel? PlacementStage => Stages.FirstOrDefault(s => s.Kind == StageKinds.Placement);

    public bool IsPlacementOfficial => PlacementStage?.Status == StageStatuses.Official;

    public bool IsFinaleOfficial => Finale?.OfficialAt is not null;

    /// <summary>Finalists: by finishing place once entered, else by seed.</summary>
    public IReadOnlyList<PositionViewModel> Finalists()
        => [.. Positions.Where(p => p.IsFinalist == true).OrderBy(p => p.PayPosition)];

    /// <summary>The bowlers below the cut who may replace a finalist.</summary>
    public IReadOnlyList<PositionViewModel> ReplacementCandidates()
        => [.. Positions.Where(p => p.IsFinalist == false && p.CanBeChosen).OrderBy(p => p.Position)];

    public IReadOnlyList<PositionViewModel> Paid()
        => [.. Positions.Where(p => p.PaidAmount is not null).OrderBy(p => p.PayPosition)];

    /// <summary>Standings for the Official Placement card. Finalists have no place or amount until the Finale is Official.</summary>
    public IReadOnlyList<SeriesStandingViewModel> Standings()
        => [.. Positions
            .Select(p =>
            {
                var hidden = p.IsFinalist == true && !IsFinaleOfficial;
                int? standing = null;
                if (!hidden)
                {
                    standing = IsFinaleOfficial ? p.PayPosition : p.Position;
                }

                return (Seed: p.Position, Row: new SeriesStandingViewModel(
                    p.BowlerId, p.BowlerName, standing, hidden ? null : p.PaidAmount, p.TournamentPlace, p.Bowled, p.IsFinalist == true));
            })
            .OrderBy(x => x.Row.Position ?? x.Seed)
            .Select(x => x.Row)];
}

/// <summary>One Stage on the season rail.</summary>
/// <param name="Id">The Stage ID.</param>
/// <param name="Order">Position in the season, from 1.</param>
/// <param name="Kind">Qualifying, Survivor or Placement.</param>
/// <param name="Status">Pending, Computed or Official.</param>
/// <param name="IsStale">The stored output may differ from a recompute.</param>
/// <param name="NeedsSquad">A Survivor Stage with no squad, or whose squad vanished.</param>
/// <param name="CanMakeOfficial">The viewer may mark the Stage Official, and it is ready.</param>
/// <param name="SlotCount">Qualifying slots, once computed.</param>
/// <param name="VacantSlotCount">Slots not filled by a qualifier.</param>
/// <param name="TournamentId">The Stage's tournament.</param>
/// <param name="TournamentStatus">The tournament status name.</param>
/// <param name="ResolvedSquadId">The squad a Survivor Stage uses, when known.</param>
/// <param name="Entries">The bowlers who qualified in this Stage.</param>
/// <param name="AlreadyAdvanced">Bowlers inside the cut who already advanced from an earlier Stage.</param>
/// <param name="Overrides">Admin overrides on this Stage.</param>
/// <param name="Outcomes">Survivor results.</param>
/// <param name="CanAddOverride">Admin may add a bowler.</param>
/// <param name="CanRemoveOverride">Admin may remove an override.</param>
/// <param name="CanRecompute">Editor may recompute from this Stage.</param>
/// <param name="CanPickSquad">Editor may pick this Survivor Stage's squad.</param>
public sealed record StageAdvancementViewModel(
    string Id,
    int Order,
    string Kind,
    string Status,
    bool IsStale,
    bool NeedsSquad,
    bool CanMakeOfficial,
    int? SlotCount,
    int? VacantSlotCount,
    string TournamentId,
    string TournamentStatus,
    string? ResolvedSquadId,
    IReadOnlyList<FieldEntryViewModel> Entries,
    IReadOnlyList<AlreadyAdvancedViewModel> AlreadyAdvanced,
    IReadOnlyList<StageOverrideViewModel> Overrides,
    IReadOnlyList<SurvivorOutcomeViewModel> Outcomes,
    bool CanAddOverride,
    bool CanRemoveOverride,
    bool CanRecompute,
    bool CanPickSquad)
{
    /// <summary>The tournament was cancelled, so the Stage can be removed.</summary>
    public bool IsTournamentCancelled => TournamentStatus == TournamentStatuses.Cancelled;
}

/// <summary>A bowler's place in the Series field.</summary>
/// <param name="BowlerId">The bowler.</param>
/// <param name="BowlerName">The bowler's name.</param>
/// <param name="SourceStageId">The Qualifying Stage that produced it.</param>
/// <param name="Place">Place in that Stage's tournament; null for an added bowler.</param>
/// <param name="ViaOverride">An admin added the bowler.</param>
/// <param name="CanClear">Admin may clear this slot.</param>
public sealed record FieldEntryViewModel(
    string BowlerId, string BowlerName, string SourceStageId, int? Place, bool ViaOverride, bool CanClear);

/// <summary>The Bowler of the Year point list on the admin rail.</summary>
/// <param name="TournamentId">The tournament that dates the list.</param>
/// <param name="TournamentName">That tournament's name.</param>
/// <param name="TournamentEndDate">The date the points are taken.</param>
/// <param name="Status">Pending, Computed or Official.</param>
/// <param name="IsStale">The stored list may differ from a recompute.</param>
/// <param name="Problem">Why the chosen tournament can no longer date the list.</param>
/// <param name="VacancyCount">Vacancies the Qualifying Stages left; null until all have computed.</param>
/// <param name="CanMakeOfficial">The viewer may mark the list Official, and it is ready.</param>
/// <param name="Entries">The bowlers on the list.</param>
/// <param name="Overrides">Admin picks on the list.</param>
/// <param name="CanChange">Admin may add, clear and remove while the list is Computed.</param>
/// <param name="CanRecompute">Editor may recompute from the list.</param>
public sealed record PointsListViewModel(
    string TournamentId,
    string TournamentName,
    DateOnly TournamentEndDate,
    string Status,
    bool IsStale,
    string? Problem,
    int? VacancyCount,
    bool CanMakeOfficial,
    IReadOnlyList<PointsListEntryViewModel> Entries,
    IReadOnlyList<StageOverrideViewModel> Overrides,
    bool CanChange,
    bool CanRecompute);

/// <summary>A bowler on the point list.</summary>
/// <param name="BowlerId">The bowler.</param>
/// <param name="BowlerName">The bowler's name.</param>
/// <param name="Points">Bowler of the Year points.</param>
/// <param name="CanClear">Admin may clear this bowler. A picked bowler is removed through the override instead.</param>
public sealed record PointsListEntryViewModel(string BowlerId, string BowlerName, int Points, bool CanClear);

/// <summary>A bowler inside a Stage's cut who already advanced from an earlier Stage.</summary>
/// <param name="BowlerId">The bowler.</param>
/// <param name="BowlerName">The bowler's name.</param>
/// <param name="Place">Place in this Stage's tournament.</param>
/// <param name="EarlierStageOrder">The earlier Stage the bowler advanced from.</param>
public sealed record AlreadyAdvancedViewModel(string BowlerId, string BowlerName, int Place, int EarlierStageOrder);

/// <summary>An admin Add or Clear on a Qualifying Stage or the point list.</summary>
/// <param name="OverrideId">The override.</param>
/// <param name="BowlerId">The bowler added or cleared.</param>
/// <param name="BowlerName">The bowler's name.</param>
/// <param name="Kind">Add or Clear.</param>
/// <param name="Reason">Why the admin made the change.</param>
/// <param name="CreatedAt">When, in the viewer's time zone.</param>
/// <param name="Applied">False once the override's target changed.</param>
public sealed record StageOverrideViewModel(
    string OverrideId, string BowlerId, string BowlerName, string Kind, string Reason, DateTimeOffset CreatedAt, bool Applied);

/// <summary>A bowler's Survivor Round result.</summary>
/// <param name="BowlerId">The bowler.</param>
/// <param name="BowlerName">The bowler's name.</param>
/// <param name="BlockTotal">Null when the bowler has no full block.</param>
/// <param name="Advanced">The bowler advanced.</param>
public sealed record SurvivorOutcomeViewModel(string BowlerId, string BowlerName, int? BlockTotal, bool Advanced);

/// <summary>A bowler's Series Position.</summary>
/// <param name="BowlerId">The bowler.</param>
/// <param name="BowlerName">The bowler's name.</param>
/// <param name="Position">1-based position.</param>
/// <param name="Bowled">The bowler bowled the Placement Stage.</param>
/// <param name="IsFinalist">Null when the Series has no Finale.</param>
/// <param name="TournamentPlace">Place in the Placement Stage's tournament; null when unplaced.</param>
/// <param name="ComputedPosition">The position the last compute gave.</param>
/// <param name="FinalePosition">The entered Finale finishing position.</param>
/// <param name="SettledBy">The step that pays this position: see <see cref="PayoutSteps"/>.</param>
/// <param name="PrizeAmount">The prize amount for the paying position; null when not set.</param>
/// <param name="PaidAmount">The amount saved for this bowler.</param>
/// <param name="CanBeChosen">False when the bowler cannot be picked as a replacement finalist.</param>
public sealed record PositionViewModel(
    string BowlerId, string BowlerName, int Position, bool Bowled, bool? IsFinalist, int? TournamentPlace = null,
    int? ComputedPosition = null, int? FinalePosition = null, string SettledBy = PayoutSteps.Placement,
    decimal? PrizeAmount = null, decimal? PaidAmount = null, bool CanBeChosen = true)
{
    /// <summary>The position the prize and any saved payout belong to.</summary>
    public int PayPosition => FinalePosition ?? Position;

    /// <summary>A replacement moved this bowler.</summary>
    public bool IsReplaced => ComputedPosition is { } computed && computed != Position;
}

/// <summary>The Finale's state.</summary>
public sealed record AdvancementFinaleViewModel(
    int FinalistCount, DateTimeOffset? OfficialAt, bool CanReplace, bool CanEnterOrder, bool CanMarkOfficial);

/// <summary>The values of SeriesPositionResponse.SettledBy.</summary>
public static class PayoutSteps
{
    /// <summary>Paid when the Placement Round is marked Official.</summary>
    public const string Placement = "Placement";

    /// <summary>Paid when the Finale is marked Official.</summary>
    public const string Finale = "Finale";
}

/// <summary>A bowler the Add bowler picker offers.</summary>
/// <param name="BowlerId">The bowler.</param>
/// <param name="BowlerName">The bowler's name.</param>
/// <param name="Place">Place in the Stage's tournament.</param>
/// <param name="Label">Picker text, such as "Marcus Alvarez (12th)".</param>
public sealed record StageResultViewModel(string BowlerId, string BowlerName, int Place, string Label);

/// <summary>A squad the Pick squad dialog offers.</summary>
/// <param name="SquadId">The squad.</param>
/// <param name="Label">"9:30 AM on 7/12".</param>
/// <param name="Detail">"Has scores · Current".</param>
/// <param name="HasScores">The squad has score rows.</param>
/// <param name="IsSelected">The Stage uses this squad now.</param>
public sealed record StageSquadViewModel(string SquadId, string Label, string Detail, bool HasScores, bool IsSelected);

/// <summary>What the override dialog hands the page.</summary>
/// <param name="BowlerId">The bowler to add or clear.</param>
/// <param name="BowlerName">For the toast.</param>
/// <param name="Reason">Trimmed.</param>
/// <param name="Points">The added bowler's points; null except when adding to the point list.</param>
public sealed record StageOverrideSubmission(string BowlerId, string BowlerName, string Reason, int? Points = null);