using ErrorOr;

using Humanizer;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.ListSquads;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Detail;
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>One squad's lane pairs and bowlers, for staff. It keeps itself up to date.</summary>
public sealed partial class LaneAssignmentsPage : ComponentBase, IDisposable
{
    internal static readonly TimeSpan ShowMovesFor = TimeSpan.FromSeconds(6);

    private const string ScheduledStatus = "Scheduled";
    private const int MostAnswers = 8;

    // Ends when the squad changes or the page closes, and with it every read and the live updates.
    private CancellationTokenSource? _visit;
    private CancellationTokenSource? _moves;

    private string? _openTournamentId;
    private string? _openSquadId;

    private IReadOnlyList<PortalSquad>? _squads;
    private string? _currentSquadId;
    private bool _hasEnded;

    private PortalSquad? _squad;
    private bool _isUnknownSquad;
    private bool _isRefused;
    private string? _errorMessage;

    private SquadLanesViewModel? _lanes;
    private DateTimeOffset? _lastReadAt;
    private LiveState _state;
    private string? _updatedText;
    private IReadOnlySet<string> _movedIds = RegistrationChanges.None.MovedIds;

    private string _term = string.Empty;
    private IReadOnlyList<string> _words = [];

    private LaneBoard? _board;
    private NoLaneList? _noLane;

    [Inject] private ApiExecutor ApiExecutor { get; set; } = default!;

    [Inject] private ITournamentsApi TournamentsApi { get; set; } = default!;

    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;

    [Inject] private ITournamentChangeStreams ChangeStreams { get; set; } = default!;

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Inject] private TimeProvider TimeProvider { get; set; } = default!;

    [Inject] private ILogger<LaneAssignmentsPage> Logger { get; set; } = default!;

    /// <summary>The tournament's ID.</summary>
    [Parameter]
    public string Id { get; set; } = string.Empty;

    /// <summary>The squad's ID, or null to go on to the current squad.</summary>
    [Parameter]
    public string? SquadId { get; set; }

    private IReadOnlyList<RegistrationViewModel> Matches()
        => _lanes is null || _words.Count == 0
            ? []
            : [.. _lanes.Registrations.Where(registration => registration.Matches(_words))];

    // Nothing to show yet, and no reason why not.
    private bool IsLoading
        => _lanes is null && !_isRefused && !_isUnknownSquad && _errorMessage is null && _squads is not { Count: 0 };

    private string FoundText
    {
        get
        {
            if (_words.Count == 0)
            {
                return string.Empty;
            }

            var count = Matches().Count;

            if (count == 0)
            {
                return "No bowlers match “" + _term.Trim() + "”.";
            }

            var text = "bowler".ToQuantity(count, formatProvider: DisplayCulture.English) + (count == 1 ? " matches." : " match.");

            return count > MostAnswers
                ? text + " The first " + MostAnswers.ToString(DisplayCulture.English) + " are here, and all are marked below."
                : text;
        }
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
        => Id == _openTournamentId && SquadId == _openSquadId ? Task.CompletedTask : OpenAsync();

    /// <inheritdoc />
    public void Dispose()
    {
        Cancel(ref _visit);
        Cancel(ref _moves);
    }

    private string HrefFor(string squadId) => TournamentAreas.LaneAssignments.Href(Id, squadId);

    // A newer visit cancels this one. Blazor ignores the cancellation that then comes out of here.
    private async Task OpenAsync()
    {
        var visit = StartVisit();

        // Read again with no squad in the address: the one that was current may since have been removed.
        if (_squads is null || SquadId is null)
        {
            var loaded = await LoadTournamentAsync(visit);

            if (loaded.IsError)
            {
                _errorMessage = loaded.FirstError.Description;

                if (MayPass(loaded.FirstError))
                {
                    _ = FollowAsync(visit);
                }

                return;
            }
        }

        if (SquadId is null)
        {
            if (_currentSquadId is not null)
            {
                GoToSquad(_currentSquadId);
            }
            else if (!_hasEnded)
            {
                // No squads yet. Watch for the first one.
                _ = FollowAsync(visit);
            }

            return;
        }

        _squad = FindSquad();
        _isUnknownSquad = _squad is null;

        // A failed read is followed too, so the list shows by itself once the API answers.
        if (_squad is not null && await ReadAsync(visit) != LiveReadResult.Finished && !_hasEnded)
        {
            // Not through DetachedTask: these reads need this person's sign-in.
            _ = FollowAsync(visit);
        }
    }

    // The squad belongs in the address, so that a refresh or a shared link keeps it.
    private void GoToSquad(string squadId)
    {
        // A slow load can end after the person has clicked away. They must not be pulled back.
        var path = new Uri(Navigation.Uri).AbsolutePath.TrimEnd('/');

        if (path.EndsWith(TournamentAreas.LaneAssignments.Href(Id), StringComparison.OrdinalIgnoreCase))
        {
            Navigation.NavigateTo(HrefFor(squadId), replace: true);
        }
    }

    private CancellationToken StartVisit()
    {
        Cancel(ref _visit);
        Cancel(ref _moves);
        _visit = new CancellationTokenSource();

        if (Id != _openTournamentId)
        {
            _squads = null;
            _currentSquadId = null;
        }

        _openTournamentId = Id;
        _openSquadId = SquadId;
        _squad = null;
        _isUnknownSquad = false;
        _isRefused = false;
        _errorMessage = null;
        _lanes = null;
        _lastReadAt = null;
        _state = LiveState.Connecting;
        _updatedText = null;
        _movedIds = RegistrationChanges.None.MovedIds;
        _term = string.Empty;
        _words = [];

        return _visit.Token;
    }

    private PortalSquad? FindSquad()
        => _squads!.FirstOrDefault(squad => string.Equals(squad.Id, SquadId, StringComparison.OrdinalIgnoreCase));

    private async Task<ErrorOr<Success>> LoadTournamentAsync(CancellationToken visit)
    {
        // Neither call needs the other, so both run at once.
        var tournamentTask = TournamentLoader.LoadAsync(Id, visit);
        var squadsTask = ApiExecutor.ExecuteAsync(
            "TournamentsApi", "ListSquads", ct => TournamentsApi.ListSquadsAsync(Id, ct), visit);
        await Task.WhenAll(tournamentTask, squadsTask);
        visit.ThrowIfCancellationRequested();

        var tournament = await tournamentTask;
        var squads = await squadsTask;

        if (tournament.IsError || squads.IsError)
        {
            return tournament.IsError ? tournament.FirstError : squads.FirstError;
        }

        _hasEnded = tournament.Value.Status != ScheduledStatus;
        _squads = PortalSquad.ListFrom(squads.Value.Items);
        _currentSquadId = SquadOrder.Current(squads.Value.Items, squad => squad.StartsAt, TimeProvider.GetUtcNow())?.SquadId;

        return Result.Success;
    }

    // The signal that calls for a new read also covers the squads, and whether the tournament is over.
    private async Task<LiveReadResult> RefreshAsync(CancellationToken visit)
    {
        if (_squad is null)
        {
            return await RefreshSquadsAsync(visit);
        }

        // Read together, so that a change shows sooner. A removed squad's list is thrown away below.
        var loadTask = LoadTournamentAsync(visit);
        var readTask = ReadAsync(visit);
        await Task.WhenAll(loadTask, readTask);

        var loaded = await loadTask;
        _squad = FindSquad();

        if (_squad is null)
        {
            _isUnknownSquad = true;
            _lanes = null;
            return AfterLoad(loaded);
        }

        var read = await readTask;

        return read == LiveReadResult.Worked ? AfterLoad(loaded) : read;
    }

    // With no squad to read (none entered yet, the shown one removed, or a first load that failed), the squad list
    // is still followed.
    private async Task<LiveReadResult> RefreshSquadsAsync(CancellationToken visit)
    {
        var loaded = await LoadTournamentAsync(visit);

        if (loaded.IsError)
        {
            return LiveReadResult.Failed;
        }

        _errorMessage = null;

        if (SquadId is null)
        {
            if (_currentSquadId is not null)
            {
                GoToSquad(_currentSquadId);
            }

            return AfterLoad(loaded);
        }

        _squad = FindSquad();
        _isUnknownSquad = _squad is null;

        if (_squad is null)
        {
            return AfterLoad(loaded);
        }

        var read = await ReadAsync(visit);

        return read == LiveReadResult.Worked ? AfterLoad(loaded) : read;
    }

    // A missing tournament or a refusal will not mend by asking again.
    private static bool MayPass(Error error)
        => error.Type is not (ErrorType.NotFound or ErrorType.Unauthorized) && !error.IsPermissionRefusal;

    private LiveReadResult AfterLoad(ErrorOr<Success> loaded)
        => (loaded.IsError, _hasEnded) switch
        {
            (true, _) => LiveReadResult.Failed,
            (false, true) => LiveReadResult.Finished,
            _ => LiveReadResult.Worked
        };

    private async Task<LiveReadResult> ReadAsync(CancellationToken visit)
    {
        // Held here: a refresh changes _squad while this read is still out.
        var squadId = _squad!.Id;
        var result = await ApiExecutor.ExecuteAsync(
            "TournamentsApi", "ListRegistrations", ct => TournamentsApi.ListRegistrationsAsync(Id, squadId, ct), visit);

        // The answer to an earlier visit must not show on this one.
        visit.ThrowIfCancellationRequested();

        if (!result.IsError)
        {
            Show(result.Value.ToViewModel());
            return LiveReadResult.Worked;
        }

        var error = result.FirstError;
        _isRefused = error.Type == ErrorType.Unauthorized || error.IsPermissionRefusal;
        _isUnknownSquad = error.Type == ErrorType.NotFound;

        if (_isRefused || _isUnknownSquad)
        {
            // Names, and who has not paid, must not stay on the screen.
            _lanes = null;
            return LiveReadResult.Finished;
        }

        if (_lanes is null)
        {
            _errorMessage = error.Description;
        }

        return LiveReadResult.Failed;
    }

    private void Show(SquadLanesViewModel lanes)
    {
        var changes = _lanes is { } before ? RegistrationChanges.Between(before, lanes) : RegistrationChanges.None;

        _lanes = lanes;
        _errorMessage = null;
        _lastReadAt = TimeProvider.GetUtcNow();

        if (changes.Text is not null)
        {
            _updatedText = changes.Text;
            _movedIds = changes.MovedIds;
            _ = EndMovesLaterAsync();
        }
    }

    // Every step runs in this page's circuit, which is what lets it change the page.
    private async Task FollowAsync(CancellationToken visit)
    {
        try
        {
            using var changes = ChangeStreams.Watch(Id);
            await new LiveReader(changes, TimeProvider).RunAsync(RefreshAsync, ShowState, visit);
        }
        catch (OperationCanceledException) when (visit.IsCancellationRequested)
        {
            // The person moved on.
        }
#pragma warning disable CA1031 // Nothing waits for this task, so a failure would go unseen.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            Logger.LogLaneUpdatesStopped(Id, ex);
            ShowState(LiveState.Off);
        }
    }

    private void ShowState(LiveState state)
    {
        _state = state;
        StateHasChanged();
    }

    private async Task EndMovesLaterAsync()
    {
        Cancel(ref _moves);
        var moves = _moves = new CancellationTokenSource();

        try
        {
            await Task.Delay(ShowMovesFor, TimeProvider, moves.Token);
        }
        catch (OperationCanceledException)
        {
            return; // A newer change took over, or the person moved on.
        }

        // The wait can finish just before a newer change cancels it. The newer marks are not this one's to clear.
        if (_moves != moves)
        {
            return;
        }

        _updatedText = null;
        _movedIds = RegistrationChanges.None.MovedIds;
        StateHasChanged();
    }

    private void Search() => _words = EligibleBowlerSearchTerm.From(_term).Words;

    private async Task JumpToAsync(RegistrationViewModel registration)
    {
        if (registration.FirstLane is { } firstLane && _board is not null)
        {
            await _board.FocusAsync(firstLane);
        }
        else if (_noLane is not null)
        {
            await _noLane.FocusAsync();
        }
    }

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }
}

internal static partial class LaneAssignmentsPageLogMessages
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Live lane updates for tournament {TournamentId} stopped on a staff page.")]
    public static partial void LogLaneUpdatesStopped(this ILogger<LaneAssignmentsPage> logger, string tournamentId, Exception exception);
}