using Humanizer;

using Microsoft.AspNetCore.Components;

using Neba.Website.Server.LiveUpdates;

namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>The lane assignments section of a tournament's page. It keeps itself up to date.</summary>
public sealed partial class LaneAssignments : ComponentBase, IDisposable
{
    internal static readonly TimeSpan HighlightFor = TimeSpan.FromSeconds(6);

    private readonly CancellationTokenSource _disposed = new();
    private readonly Dictionary<string, bool> _openSquads = [];
    private readonly HashSet<string> _closedInSearch = [];

    private ILaneAssignmentsSubscription? _subscription;
    private LaneAssignmentsSnapshot _snapshot = LaneAssignmentsSnapshot.Initial;
    private DateTimeOffset _openedAt;
    private IReadOnlyList<LaneSquadViewModel> _shown = [];
    private IReadOnlyList<string> _words = [];
    private string _term = string.Empty;

    // The term the count belongs to. While someone types, _term is ahead of it.
    private string _appliedTerm = string.Empty;
    private int _matchCount;
    private string? _updatedText;
    private IReadOnlySet<(string SquadId, LaneRowViewModel Row)> _changedRows = LaneChanges.None.Added;
    private CancellationTokenSource? _debounce;
    private CancellationTokenSource? _highlight;

    [Inject] private ILaneAssignmentsFeed Feed { get; set; } = default!;

    [Inject] private TimeProvider TimeProvider { get; set; } = default!;

    /// <summary>The tournament's ID.</summary>
    [Parameter, EditorRequired]
    public string TournamentId { get; set; } = string.Empty;

    /// <summary>How long typing must pause before the list is filtered.</summary>
    [Parameter]
    public int DebounceMilliseconds { get; set; } = 200;

    /// <summary>Hides the heading from sight, for a page that already names the section.</summary>
    [Parameter]
    public bool HideHeading { get; set; }

    private bool HasLanes => _snapshot.Lanes is { HasLanes: true };

    private bool IsSearching => _words.Count > 0;

    // With no lanes yet there is nothing to be live about, unless the page cannot tell.
    private bool ShowStatus => HasLanes || _snapshot.State is LiveState.Reconnecting or LiveState.Off;

    private string FoundText
    {
        get
        {
            if (!IsSearching)
            {
                return string.Empty;
            }

            if (_matchCount == 0)
            {
                return $"No bowlers match “{_appliedTerm.Trim()}”.";
            }

            var bowlers = "bowler".ToQuantity(_matchCount, formatProvider: DisplayCulture.English);

            return _matchCount == 1 ? $"{bowlers} matches" : $"{bowlers} match";
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        // The order of the squads is settled now, so that none moves while someone reads.
        _openedAt = TimeProvider.GetUtcNow();
        _subscription = Feed.Subscribe(TournamentId, OnFeedChanged);
        _snapshot = _subscription.Current;
        Arrange();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _subscription?.Dispose();
        _disposed.Cancel();
        _disposed.Dispose();
        Cancel(ref _debounce);
        Cancel(ref _highlight);
    }

    // Runs on the feed's thread, so it only queues the work for this page's circuit.
    private void OnFeedChanged(LaneAssignmentsSnapshot snapshot)
        => _ = InvokeAsync(() => ShowAsync(snapshot));

    // Nothing waits for this, so an error has to be handed to Blazor or it is never seen.
    private async Task ShowAsync(LaneAssignmentsSnapshot snapshot)
    {
        if (_disposed.IsCancellationRequested)
        {
            return;
        }

        try
        {
            await ApplyAsync(snapshot);
        }
#pragma warning disable CA1031 // Blazor takes it from here, as it does for an error in an event handler.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            await DispatchExceptionAsync(ex);
        }
    }

    private Task ApplyAsync(LaneAssignmentsSnapshot snapshot)
    {
        var changes = _snapshot.Lanes is { } before && snapshot.Lanes is { HasEnded: false } after
            ? LaneChanges.Between(before, after)
            : LaneChanges.None;

        _snapshot = snapshot;
        Arrange();

        // Only what the visitor can see: a hidden change says nothing.
        var text = changes.Describe((squadId, row) => IsOpen(squadId) && row.Matches(_words));

        if (text is null)
        {
            StateHasChanged();
            return Task.CompletedTask;
        }

        _updatedText = text;
        _changedRows = changes.Added;
        StateHasChanged();
        return EndHighlightLaterAsync();
    }

    private async Task EndHighlightLaterAsync()
    {
        Cancel(ref _highlight);
        var highlight = _highlight = new CancellationTokenSource();

        try
        {
            await Task.Delay(HighlightFor, TimeProvider, highlight.Token);
        }
        catch (OperationCanceledException)
        {
            return; // A newer change took over, or the visitor left.
        }

        // The wait can finish just before a newer change cancels it. The newer highlight is not this one's to clear.
        if (_highlight != highlight)
        {
            return;
        }

        _updatedText = null;
        _changedRows = LaneChanges.None.Added;
        StateHasChanged();
    }

    private async Task SearchAsync()
    {
        Cancel(ref _debounce);

        if (DebounceMilliseconds > 0)
        {
            var search = _debounce = new CancellationTokenSource();

            try
            {
                await Task.Delay(DebounceMilliseconds, search.Token);
            }
            catch (OperationCanceledException)
            {
                return; // A newer keystroke replaced this search.
            }
        }

        _appliedTerm = _term;
        _words = EligibleBowlerSearchTerm.From(_appliedTerm).Words;
        _closedInSearch.Clear();
        Arrange();
    }

    private void Arrange()
    {
        var squads = SquadOrder.Arrange(_snapshot.Lanes?.Squads ?? [], _openedAt);

        _shown = IsSearching
            ? [.. squads
                .Select(squad => squad with { Rows = [.. squad.Rows.Where(row => row.Matches(_words))] })
                .Where(squad => squad.Rows.Count > 0)]
            : squads;

        _matchCount = IsSearching ? _shown.Sum(squad => squad.Rows.Count) : 0;
    }

    // A search opens every squad with a match and leaves what the visitor had opened as it was.
    private bool IsOpen(string squadId)
    {
        if (IsSearching)
        {
            return !_closedInSearch.Contains(squadId);
        }

        // Until the visitor opens or closes one, only the first squad is open.
        return _openSquads.TryGetValue(squadId, out var isOpen)
            ? isOpen
            : _shown.Count > 0 && _shown[0].Id == squadId;
    }

    private void Toggle(string squadId)
    {
        if (!IsSearching)
        {
            _openSquads[squadId] = !IsOpen(squadId);
        }
        else if (!_closedInSearch.Remove(squadId))
        {
            _closedInSearch.Add(squadId);
        }
    }

    // Labels follow the clock. A search shows how many match instead.
    private string LabelOf(LaneSquadViewModel squad)
        => IsSearching
            ? "match".ToQuantity(squad.Rows.Count, formatProvider: DisplayCulture.English)
            : SquadOrder.Label(squad, _snapshot.Lanes!.Squads, TimeProvider.GetUtcNow());

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }
}