using System.Net;

using ErrorOr;

using Microsoft.AspNetCore.Authorization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.CreateStageOverride;
using Neba.Api.Contracts.Series.GetSeriesAdvancement;
using Neba.Api.Contracts.Series.GetSeriesAdvancers;
using Neba.Api.Contracts.Series.MakeStageOfficial;
using Neba.Api.Contracts.Series.PickStageSquad;
using Neba.Api.Contracts.Series.RecomputeSeriesAdvancement;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

using Refit;

namespace Neba.Website.Server.Series;

/// <summary>The Series page: the advancement rail for Series.EditSeries holders.</summary>
public partial class SeriesDetail
{
    private const string ApiName = "SeriesApi";

    private enum AdvancementState { Hidden, Loading, Loaded, Failed }

    private enum WriteOutcome { Saved, Conflict, Failed }

    private sealed record OverrideTarget(string StageId, string Kind, FieldEntryViewModel? Entry);

    private sealed record MakeOfficialTarget(string StageId, int Order);

    // A null StageId means the point list.
    private sealed record RecomputeTarget(string? StageId, int Order, IReadOnlyList<int> OfficialOrders, bool IncludesPointsList = false);

    private sealed record RemoveTarget(string StageId, int Order, StageOverrideViewModel Override);

    private string? _advancementSeriesId;
    private bool _canView;
    private bool _canEdit;
    private bool _canManage;
    private bool _canMakeOfficial;
    private AdvancementState _advancementState = AdvancementState.Hidden;
    private SeriesAdvancementViewModel? _advancement;
    private SeriesAdvancersViewModel _advancers = new([], null);
    private int _version; // set by every successful advancement GET; every write sends it
    private bool _isWriting;
    private readonly HashSet<string> _expandedStageIds = [];

    private readonly Dictionary<string, IReadOnlyList<StageResultViewModel>> _stageResults = [];
    private OverrideTarget? _overrideTarget;
    private IReadOnlyList<StageResultViewModel> _addChoices = [];
    private bool _isResultsLoading;
    private string? _resultsError;

    private string? _squadStageId;
    private IReadOnlyList<StageSquadViewModel> _squads = [];
    private bool _isSquadsLoading;
    private string? _squadsError;

    private MakeOfficialTarget? _makeOfficialTarget;
    private RecomputeTarget? _recomputeTarget;
    private RemoveTarget? _removeTarget;

    private bool ShowRail => _canView && _advancementState is AdvancementState.Loading or AdvancementState.Loaded;

    private StageAdvancementViewModel? SquadStage => _squadStageId is { } id ? _advancement?.StageById(id) : null;

    private SeriesStageViewModel? SquadDetail => _squadStageId is { } id ? _model?.Stages.FirstOrDefault(s => s.Id == id) : null;

    private StageAdvancementViewModel? OverrideStage => _overrideTarget is { } target ? _advancement?.StageById(target.StageId) : null;

    private SeriesStageViewModel? OverrideDetail => _overrideTarget is { } target ? _model?.Stages.FirstOrDefault(s => s.Id == target.StageId) : null;

    private string OverrideLead => SeriesDisplay.OverrideLead(
        _overrideTarget?.Kind ?? OverrideKinds.Add, OverrideStage?.Order ?? 0, OverrideDetail?.TournamentName ?? string.Empty);

    private string RemoveMessage => _removeTarget is { } target ? SeriesDisplay.RemoveOverrideMessage(target.Override, target.Order) : string.Empty;

    private string MakeOfficialTitle => _makeOfficialTarget is { } target ? SeriesDisplay.MakeOfficialTitle(target.Order) : string.Empty;

    private string MakeOfficialMessage => _makeOfficialTarget is { } target ? SeriesDisplay.MakeOfficialMessage(target.Order) : string.Empty;

    private string RecomputeTitle => _recomputeTarget switch
    {
        null => string.Empty,
        { StageId: null } => SeriesDisplay.PointsListRecomputeTitle,
        var target => SeriesDisplay.RecomputeTitle(target.Order),
    };

    private string RecomputeMessage => _recomputeTarget switch
    {
        null => string.Empty,
        { IncludesPointsList: true } target => SeriesDisplay.OfficialPointsListResetMessage(target.OfficialOrders),
        var target => SeriesDisplay.OfficialResetMessage(target.OfficialOrders),
    };

    private void ResetAdvancementFor(string seriesId)
    {
        if (_advancementSeriesId == seriesId)
        {
            return;
        }

        _advancementSeriesId = seriesId;
        _advancement = null;
        _advancers = new([], null);
        _advancementState = AdvancementState.Hidden;
        _canView = false;
        _canEdit = false;
        _canManage = false;
        _canMakeOfficial = false;
        _version = 0;
        _expandedStageIds.Clear();
        ResetPayoutState();
        _squadStageId = null;
        _makeOfficialTarget = null;
        _recomputeTarget = null;
        _overrideTarget = null;
        _removeTarget = null;
        _stageResults.Clear();
        _addChoices = [];
        ResetPointsListState();
    }

    /// <summary>Checks the two permissions in code (an AuthorizeView cannot gate a fetch), then loads once.</summary>
    private async Task LoadAdvancementForViewerAsync()
    {
        if (_model is null)
        {
            return;
        }

        var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        var view = await AuthorizationService.AuthorizeAsync(authState.User, Permissions.CanViewSeriesAdvancementPolicyName);
        _canView = view.Succeeded;
        if (!_canView)
        {
            _canEdit = false;
            _canManage = false;
            _canMakeOfficial = false;
            _canManageFinale = false;
            _canManagePayouts = false;
            _advancementState = AdvancementState.Hidden;
            StateHasChanged(); // advancers are optional, so show the page without waiting for them
            await LoadAdvancersAsync();
            return;
        }

        var edit = await AuthorizationService.AuthorizeAsync(authState.User, Permissions.EditSeries.PolicyName);
        _canEdit = edit.Succeeded;

        var manage = await AuthorizationService.AuthorizeAsync(authState.User, Permissions.ManageAdvancement.PolicyName);
        _canManage = manage.Succeeded;

        var makeOfficial = await AuthorizationService.AuthorizeAsync(authState.User, Permissions.MakeStageOfficial.PolicyName);
        _canMakeOfficial = makeOfficial.Succeeded;

        var manageFinale = await AuthorizationService.AuthorizeAsync(authState.User, Permissions.ManageFinale.PolicyName);
        _canManageFinale = manageFinale.Succeeded;

        var managePayouts = await AuthorizationService.AuthorizeAsync(authState.User, Permissions.ManagePayouts.PolicyName);
        _canManagePayouts = managePayouts.Succeeded;

        if (_advancement is null)
        {
            _advancementState = AdvancementState.Loading;
            StateHasChanged(); // show the skeleton rows while the call runs
        }

        await ReloadAdvancementAndAdvancersAsync(); // the advancers give the Champion, and the public view after a 403
    }

    // Both calls run at once. The advancers are applied last, because what they open depends on how the rail loaded.
    private async Task ReloadAdvancementAndAdvancersAsync()
    {
        var advancers = FetchAdvancersAsync();
        await LoadAdvancementAsync();
        ApplyAdvancers(await advancers);
    }

    /// <summary>The public view: names from Official Stages only. A failed load shows nothing, as the page works without it.</summary>
    private async Task LoadAdvancersAsync() => ApplyAdvancers(await FetchAdvancersAsync());

    private Task<ErrorOr<SeriesAdvancersResponse>> FetchAdvancersAsync()
        => ApiExecutor.ExecuteAsync(ApiName, "GetSeriesAdvancers", ct => SeriesApi.GetSeriesAdvancersAsync(Id, ct));

    private void ApplyAdvancers(ErrorOr<SeriesAdvancersResponse> result)
    {
        var firstLoad = _advancers.Stages.Count == 0;
        _advancers = result.IsError ? new([], null) : result.Value.ToViewModel();

        if (_canView && _advancementState != AdvancementState.Failed)
        {
            return; // the rail owns its own expansion
        }

        var standings = _advancers.Standings();
        SyncStandingsGroups(standings);

        // Stages open with their results showing on the first load only, and only while there are no standings to show.
        if (firstLoad && standings.Count == 0)
        {
            foreach (var stage in _advancers.Stages)
            {
                _expandedStageIds.Add(stage.Id);
            }

            if (_advancers.PointsList is not null)
            {
                _expandedStageIds.Add(SeriesDisplay.PointsListKey);
            }
        }
    }

    private Task RetryAdvancementAsync()
    {
        _advancementState = AdvancementState.Loading;
        return LoadAdvancementAsync();
    }

    /// <summary>
    /// A reload keeps the old data on screen until the new data arrives. ApiExecutor cannot tell a 403
    /// from a 500, so the status is read inside the call.
    /// </summary>
    private async Task LoadAdvancementAsync()
    {
        HttpStatusCode? status = null;

        async Task<IApiResponse<SeriesAdvancementResponse>> CallAsync(CancellationToken ct)
        {
            var response = await SeriesApi.GetSeriesAdvancementAsync(Id, ct);
            status = response.StatusCode;
            return response;
        }

        var result = await ApiExecutor.ExecuteAsync(ApiName, "GetSeriesAdvancement", CallAsync);

        if (result.IsError)
        {
            HandleAdvancementLoadError(status);
            return;
        }

        var response = result.Value;
        var localTimes = new Dictionary<DateTimeOffset, DateTimeOffset>();
        foreach (var utc in response.Instants())
        {
            localTimes[utc] = await ClientTimeZoneService.ToLocalAsync(utc);
        }

        _advancement = response.ToViewModel(
            new AdvancementAccess(_canView, _canEdit, _canManage, _canMakeOfficial, _canManageFinale, _canManagePayouts), localTimes);
        _version = _advancement.Version;
        _advancementState = AdvancementState.Loaded;
        ApplyPayoutView();
    }

    private void HandleAdvancementLoadError(HttpStatusCode? status)
    {
        if (status == HttpStatusCode.Forbidden)
        {
            // The viewer lost the permission after the circuit opened: hide the section, no toast.
            _canView = false;
            _canEdit = false;
            _canManage = false;
            _canMakeOfficial = false;
            _canManageFinale = false;
            _canManagePayouts = false;
            _advancement = null;
            _advancementState = AdvancementState.Hidden;
            return;
        }

        if (_advancement is not null)
        {
            ToastService.Show("Reload Failed", SeriesDisplay.AdvancementReloadFailed, NotifySeverity.Warning);
            return;
        }

        _advancementState = AdvancementState.Failed;
    }

    private void ToggleStageById(string stageId) => ToggleStage(stageId);

    private void ToggleStage(string stageId)
    {
        if (!_expandedStageIds.Remove(stageId))
        {
            _expandedStageIds.Add(stageId);
        }
    }

    // ---- Settling a write ----

    /// <summary>
    /// 2xx: toast and reload. 409 from an out-of-date page: toast the API's reason and reload (the caller's dialog closes). Anything else is
    /// <see cref="WriteOutcome.Failed"/>, and the caller shows it.
    /// </summary>
    private async Task<WriteOutcome> SettleWriteAsync(ErrorOr<Success> result, string successTitle, string successMessage)
    {
        if (!result.IsError)
        {
            ToastService.Show(successTitle, successMessage, NotifySeverity.Success);
            await ReloadAdvancementAndAdvancersAsync();
            return WriteOutcome.Saved;
        }

        // Match play that cannot be read and a busy Series are also 409s, but the page is not out of date: the caller
        // shows them as a failure.
        if (result.FirstError.Type == ErrorType.Conflict && !LeavesPageCurrent(result.FirstError))
        {
            ToastService.Show("Series Changed", result.FirstError.Description, NotifySeverity.Warning);
            await ReloadAdvancementAndAdvancersAsync();
            return WriteOutcome.Conflict;
        }

        return WriteOutcome.Failed;
    }

    private static bool LeavesPageCurrent(Error error)
        => error.GetFieldErrors().Any(field => field.Name is SeriesFieldNames.PlacementPlay or SeriesFieldNames.AdvancementBusy);

    // A dialog holding what staff typed stays open on these, so it is not lost.
    private static bool StaysInDialog(Error error)
        => error.Type == ErrorType.Validation || LeavesPageCurrent(error);

    // ---- Add bowler and Clear slot ----

    private async Task OpenAddOverrideAsync(StageAdvancementViewModel stage)
    {
        if (_isWriting || !_canManage)
        {
            return;
        }

        _overrideTarget = new OverrideTarget(stage.Id, OverrideKinds.Add, null);
        _addChoices = [];
        _resultsError = null;

        // The result rows load once per Stage; the candidate list is rebuilt on every open from the current field.
        if (!_stageResults.ContainsKey(stage.Id))
        {
            await LoadStageResultsAsync(stage.Id);
        }

        if (_stageResults.TryGetValue(stage.Id, out var results) && _advancement is not null)
        {
            _addChoices = _advancement.AddCandidates(stage.Id, results);
        }
    }

    private async Task LoadStageResultsAsync(string stageId)
    {
        _isResultsLoading = true;
        StateHasChanged(); // show the picker skeleton while the call runs
        try
        {
            var result = await ApiExecutor.ExecuteAsync(ApiName, "ListStageResults", ct => SeriesApi.ListStageResultsAsync(Id, stageId, ct));

            if (result.IsError)
            {
                _resultsError = result.FirstError.Description; // not cached, so reopening the dialog tries again
                return;
            }

            _stageResults[stageId] = [.. result.Value.Items.Select(r => r.ToViewModel())];
        }
        finally
        {
            _isResultsLoading = false;
        }
    }

    private void OpenClearOverride(StageAdvancementViewModel stage, FieldEntryViewModel entry)
    {
        if (!_isWriting && _canManage)
        {
            _overrideTarget = new OverrideTarget(stage.Id, OverrideKinds.Clear, entry);
        }
    }

    private void CloseOverrideModal() => _overrideTarget = null;

    /// <summary>
    /// A 422, or a 409 that leaves the page current, comes back to the dialog, which stays open. Any other 409 is handled
    /// here (toast and reload) and the dialog closes.
    /// Any other failure shows a toast and closes the dialog.
    /// </summary>
    private async Task<ErrorOr<Success>> SubmitOverrideAsync(StageOverrideSubmission submission)
    {
        if (_overrideTarget is not { } target || _isWriting)
        {
            return Result.Success;
        }

        var order = _advancement?.StageById(target.StageId)?.Order ?? 0;
        _isWriting = true;
        StateHasChanged();
        try
        {
            var request = new CreateStageOverrideRequest
            {
                Id = Id,
                StageId = target.StageId,
                StageOverride = new CreateStageOverrideInput
                {
                    Kind = OverrideKinds.ToValue(target.Kind),
                    BowlerId = submission.BowlerId,
                    Reason = submission.Reason,
                    Version = _version,
                },
            };

            var created = await ApiExecutor.ExecuteAsync(ApiName, "CreateStageOverride",
                ct => SeriesApi.CreateStageOverrideAsync(Id, target.StageId, request, ct));

            // The reload that follows decides the next Version, so the Version in the response is ignored.
            ErrorOr<Success> result = created.IsError ? created.Errors : Result.Success;
            var isAdd = target.Kind == OverrideKinds.Add;
            var successTitle = isAdd ? "Bowler Added" : "Slot Cleared";
            var successMessage = isAdd ? SeriesDisplay.OverrideAddedMessage(submission.BowlerName, order) : SeriesDisplay.SlotClearedMessage;

            var outcome = await SettleWriteAsync(result, successTitle, successMessage);
            if (outcome != WriteOutcome.Failed)
            {
                return Result.Success;
            }

            if (isAdd)
            {
                _stageResults.Remove(target.StageId); // a refused pick may mean the list is out of date: reload on next open
            }

            if (StaysInDialog(result.FirstError))
            {
                return result;
            }

            ToastService.Show(isAdd ? "Add Bowler Failed" : "Clear Slot Failed", result.FirstError.Description, NotifySeverity.Error);
            return Result.Success;
        }
        finally
        {
            _isWriting = false;
        }
    }

    // ---- Remove override ----

    private void OpenRemoveOverride(StageAdvancementViewModel stage, StageOverrideViewModel item)
    {
        if (!_isWriting && _canManage)
        {
            _removeTarget = new RemoveTarget(stage.Id, stage.Order, item);
        }
    }

    private void CancelRemove()
    {
        if (!_isWriting)
        {
            _removeTarget = null;
        }
    }

    private async Task ConfirmRemoveAsync()
    {
        if (_removeTarget is not { } target || _isWriting)
        {
            return;
        }

        _isWriting = true;
        try
        {
            var result = await ApiExecutor.ExecuteAsync(ApiName, "RemoveStageOverride",
                ct => SeriesApi.RemoveStageOverrideAsync(Id, target.StageId, target.Override.OverrideId, _version, ct));

            _removeTarget = null;
            var outcome = await SettleWriteAsync(result, "Override Removed", SeriesDisplay.OverrideRemovedMessage);
            if (outcome == WriteOutcome.Failed)
            {
                ToastService.Show("Remove Failed", result.FirstError.Description, NotifySeverity.Error);
            }
        }
        finally
        {
            _removeTarget = null;
            _isWriting = false;
        }
    }

    // ---- Mark official ----

    private void OpenMakeOfficial(StageAdvancementViewModel stage)
    {
        if (_isWriting || !_canMakeOfficial)
        {
            return;
        }

        // The Placement Round pays, so its confirmation lists the payouts.
        if (stage.Kind == StageKinds.Placement)
        {
            OpenPlacementPayouts(stage);
            return;
        }

        _makeOfficialTarget = new MakeOfficialTarget(stage.Id, stage.Order);
    }

    private void CancelMakeOfficial()
    {
        if (!_isWriting)
        {
            _makeOfficialTarget = null;
        }
    }

    private async Task ConfirmMakeOfficialAsync()
    {
        if (_makeOfficialTarget is not { } target || _isWriting)
        {
            return;
        }

        _isWriting = true;
        try
        {
            var request = new MakeStageOfficialRequest
            {
                Id = Id,
                StageId = target.StageId,
                Official = new MakeStageOfficialInput { Version = _version },
            };

            var result = await ApiExecutor.ExecuteAsync(ApiName, "MakeStageOfficial",
                ct => SeriesApi.MakeStageOfficialAsync(Id, target.StageId, request, ct));

            _makeOfficialTarget = null;
            var outcome = await SettleWriteAsync(result, "Tournament Official", SeriesDisplay.MadeOfficialMessage(target.Order));
            if (outcome == WriteOutcome.Failed)
            {
                ToastService.Show("Mark Official Failed", result.FirstError.Description, NotifySeverity.Error);
            }
        }
        finally
        {
            _makeOfficialTarget = null;
            _isWriting = false;
        }
    }

    // ---- Recompute ----

    /// <summary>Runs at once when no Official Stage is in range; otherwise asks first, listing the Stages it resets.</summary>
    private async Task StartRecomputeAsync(StageAdvancementViewModel stage)
    {
        if (_isWriting || _advancement is null)
        {
            return;
        }

        var official = _advancement.OfficialOrdersFrom(stage.Order);
        var includesList = _advancement.ResetsPointsList(stage.Order);
        if (official.Count == 0 && !includesList)
        {
            await RecomputeAsync(stage.Id, stage.Order, RecomputeMode.Run);
            return;
        }

        _recomputeTarget = new RecomputeTarget(stage.Id, stage.Order, official, includesList);
    }

    private Task ConfirmRecomputeAsync() => _recomputeTarget switch
    {
        null => Task.CompletedTask,
        { StageId: null } => RecomputePointsListAsync(RecomputeMode.ConfirmResetOfficial),
        var target => RecomputeAsync(target.StageId, target.Order, RecomputeMode.ConfirmResetOfficial),
    };

    private void CancelRecompute()
    {
        if (!_isWriting)
        {
            _recomputeTarget = null;
        }
    }

    private enum RecomputeMode
    {
        Run,
        ConfirmResetOfficial,
    }

    private async Task RecomputeAsync(string stageId, int order, RecomputeMode mode)
    {
        if (_isWriting)
        {
            return;
        }

        _isWriting = true;
        try
        {
            var request = new RecomputeSeriesAdvancementRequest
            {
                Id = Id,
                StageId = stageId,
                Recomputation = new RecomputeSeriesAdvancementInput { Version = _version, ConfirmResetOfficial = mode == RecomputeMode.ConfirmResetOfficial },
            };

            var result = await ApiExecutor.ExecuteAsync(ApiName, "RecomputeSeriesAdvancement",
                ct => SeriesApi.RecomputeSeriesAdvancementAsync(Id, stageId, request, ct));

            _recomputeTarget = null;
            var outcome = await SettleWriteAsync(result, "Recomputed", SeriesDisplay.RecomputedMessage(order));

            if (outcome == WriteOutcome.Failed)
            {
                ToastService.Show("Recompute Failed", result.FirstError.Description, NotifySeverity.Error);
            }
            else if (outcome == WriteOutcome.Conflict && _advancement is not null)
            {
                // A Stage became official since the page loaded: ask again with the fresh list. ApiExecutor drops the
                // API's OfficialStageOrders metadata, so the list comes from the reloaded data.
                var official = _advancement.OfficialOrdersFrom(order);
                var includesList = _advancement.ResetsPointsList(order);
                if (official.Count > 0 || includesList)
                {
                    _recomputeTarget = new RecomputeTarget(stageId, order, official, includesList);
                }
            }
        }
        finally
        {
            _isWriting = false;
        }
    }

    // ---- Pick squad ----

    private async Task OpenSquadPickerAsync(StageAdvancementViewModel stage)
    {
        if (_isWriting)
        {
            return;
        }

        _squadStageId = stage.Id;
        _squads = [];
        _squadsError = null;
        _isSquadsLoading = true;

        var result = await ApiExecutor.ExecuteAsync(ApiName, "ListStageSquads", ct => SeriesApi.ListStageSquadsAsync(Id, stage.Id, ct));
        _isSquadsLoading = false;

        if (result.IsError)
        {
            _squadsError = result.FirstError.Description;
            return;
        }

        _squads = [.. result.Value.Items.Select(s => s.ToViewModel())];
    }

    private void CloseSquadPicker() => _squadStageId = null;

    /// <summary>
    /// A 422, or a 409 that leaves the page current, comes back to the dialog, which stays open. Any other 409 is handled
    /// here (toast and reload) and the dialog closes.
    /// Any other failure shows a toast and closes the dialog.
    /// </summary>
    private async Task<ErrorOr<Success>> SubmitSquadAsync(string squadId)
    {
        if (_squadStageId is not { } stageId)
        {
            return Result.Success;
        }

        _isWriting = true;
        StateHasChanged();
        try
        {
            var request = new PickStageSquadRequest
            {
                Id = Id,
                StageId = stageId,
                Squad = new PickStageSquadInput { SquadId = squadId, Version = _version },
            };

            var result = await ApiExecutor.ExecuteAsync(ApiName, "PickStageSquad",
                ct => SeriesApi.PickStageSquadAsync(Id, stageId, request, ct));

            var outcome = await SettleWriteAsync(result, "Squad Saved", SeriesDisplay.SquadSavedMessage);
            if (outcome != WriteOutcome.Failed)
            {
                return Result.Success;
            }

            if (StaysInDialog(result.FirstError))
            {
                return result;
            }

            ToastService.Show("Pick Squad Failed", result.FirstError.Description, NotifySeverity.Error);
            return Result.Success;
        }
        finally
        {
            _isWriting = false;
        }
    }
}