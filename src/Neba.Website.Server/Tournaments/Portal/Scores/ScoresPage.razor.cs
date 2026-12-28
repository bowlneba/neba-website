using ErrorOr;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Tournaments;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Detail;
using Neba.Website.Server.Tournaments.Detail.Lanes;
using Neba.Website.Server.Tournaments.Detail.Scores;

namespace Neba.Website.Server.Tournaments.Portal.Scores;

/// <summary>One squad's scores and squad cut, for staff.</summary>
public sealed partial class ScoresPage : ComponentBase, IDisposable
{
    private const string CancelledStatus = "Cancelled";

    // Ends when the squad changes or the page closes, and with it every read.
    private CancellationTokenSource? _visit;
    private string? _openTournamentId;
    private string? _openSquadId;

    private IReadOnlyList<PortalSquad>? _squads;
    private string? _currentSquadId;
    private bool _isCancelled;

    private PortalSquad? _squad;
    private bool _isUnknownSquad;
    private bool _isRefused;
    private bool _isRead;
    private string? _errorMessage;
    private SquadSheetViewModel? _sheet;

    [Inject] private ApiExecutor ApiExecutor { get; set; } = default!;

    [Inject] private ITournamentsApi TournamentsApi { get; set; } = default!;

    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Inject] private TimeProvider TimeProvider { get; set; } = default!;

    /// <summary>The tournament's ID.</summary>
    [Parameter]
    public string Id { get; set; } = string.Empty;

    /// <summary>The squad's ID, or null to go on to the current squad.</summary>
    [Parameter]
    public string? SquadId { get; set; }

    private bool IsLoading
        => !_isRead && !_isRefused && !_isUnknownSquad && _errorMessage is null && _squads is not { Count: 0 };

    private string? PrintHref
        => _sheet is { HasScores: true } && _squad is not null ? ScoreSheetEndpoint.Href(Id, _squad.Id) : null;

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
        => Id == _openTournamentId && SquadId == _openSquadId ? Task.CompletedTask : OpenAsync();

    /// <inheritdoc />
    public void Dispose() => CancelVisit();

    private string HrefFor(string squadId) => TournamentAreas.Scores.Href(Id, squadId);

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
                return;
            }
        }

        if (SquadId is null)
        {
            if (_currentSquadId is not null)
            {
                GoToSquad(_currentSquadId);
            }

            return;
        }

        _squad = _squads!.FirstOrDefault(s => string.Equals(s.Id, SquadId, StringComparison.OrdinalIgnoreCase));
        _isUnknownSquad = _squad is null;

        if (_squad is not null)
        {
            await ReadAsync(visit);
        }
    }

    // The squad belongs in the address, so that a refresh or a shared link keeps it.
    private void GoToSquad(string squadId)
    {
        // A slow load can end after the person has clicked away. They must not be pulled back.
        var path = new Uri(Navigation.Uri).AbsolutePath.TrimEnd('/');

        if (path.EndsWith(TournamentAreas.Scores.Href(Id), StringComparison.OrdinalIgnoreCase))
        {
            Navigation.NavigateTo(HrefFor(squadId), replace: true);
        }
    }

    private CancellationToken StartVisit()
    {
        CancelVisit();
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
        _isRead = false;
        _errorMessage = null;
        _sheet = null;

        return _visit.Token;
    }

    private void CancelVisit()
    {
        _visit?.Cancel();
        _visit?.Dispose();
        _visit = null;
    }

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

        _isCancelled = tournament.Value.Status == CancelledStatus;
        _squads = PortalSquad.ListFrom(squads.Value.Items);
        _currentSquadId = SquadOrder.Current(squads.Value.Items, squad => squad.StartsAt, TimeProvider.GetUtcNow())?.SquadId;

        return Result.Success;
    }

    private async Task ReadAsync(CancellationToken visit)
    {
        var squadId = _squad!.Id;
        var result = await ApiExecutor.ExecuteAsync(
            "TournamentsApi", "GetSquadScores", ct => TournamentsApi.GetSquadScoresAsync(Id, squadId, ct), visit);

        // The answer to an earlier visit must not show on this one.
        visit.ThrowIfCancellationRequested();

        if (result.IsError)
        {
            var error = result.FirstError;
            _isRefused = error.Type == ErrorType.Unauthorized || error.IsPermissionRefusal;
            _isUnknownSquad = error.Type == ErrorType.NotFound;

            if (!_isRefused && !_isUnknownSquad)
            {
                _errorMessage = error.Description;
            }

            return;
        }

        var labels = _squads!.ToDictionary(
            s => s.Id, s => SquadScoresMappingExtensions.Label(s.StartsAt), StringComparer.OrdinalIgnoreCase);

        _sheet = result.Value.Standings?.ToSheet(labels);
        _isRead = true;
    }
}
