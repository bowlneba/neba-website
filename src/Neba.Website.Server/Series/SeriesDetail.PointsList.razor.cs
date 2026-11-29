using ErrorOr;

using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.CreatePointsListOverride;
using Neba.Api.Contracts.Series.MakePointsListOfficial;
using Neba.Api.Contracts.Series.RecomputePointsList;
using Neba.Api.Contracts.Series.RecomputeSeriesAdvancement;
using Neba.Website.Server.Notifications;

namespace Neba.Website.Server.Series;

/// <summary>The Bowler of the Year point list on the admin rail: Mark official, Recompute, and the admin picks.</summary>
public partial class SeriesDetail
{
    private sealed record PointsOverrideTarget(string Kind, PointsListEntryViewModel? Entry);

    private PointsOverrideTarget? _pointsOverrideTarget;
    private StageOverrideViewModel? _pointsRemoveTarget;
    private bool _isPointsOfficialOpen;

    private PointsListViewModel? PointsList => _advancement?.PointsList;

    // Any bowler may be added, so this searches by name and drops those who cannot be.
    private async Task<ErrorOr<List<StageResultViewModel>>> SearchPointsListBowlersAsync(
        string text, CancellationToken cancellationToken)
    {
        var result = await ApiExecutor.ExecuteAsync("BowlersApi", "SearchBowlers",
            ct => BowlersApi.SearchBowlersAsync(text, ct), cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        IReadOnlyList<StageResultViewModel> found = [.. result.Value.Items.Select(bowler => bowler.ToChoice())];

        List<StageResultViewModel> candidates = [.. _advancement?.PointsListCandidates(found) ?? []];

        return candidates;
    }

    private string PointsRemoveMessage
        => _pointsRemoveTarget is { } item ? SeriesDisplay.PointsListRemoveMessage(item) : string.Empty;

    private void ResetPointsListState()
    {
        _pointsOverrideTarget = null;
        _pointsRemoveTarget = null;
        _isPointsOfficialOpen = false;
    }

    // ---- Mark official ----

    private void OpenPointsOfficial()
    {
        if (!_isWriting && _canMakeOfficial)
        {
            _isPointsOfficialOpen = true;
        }
    }

    private void CancelPointsOfficial()
    {
        if (!_isWriting)
        {
            _isPointsOfficialOpen = false;
        }
    }

    private async Task ConfirmPointsOfficialAsync()
    {
        if (!_isPointsOfficialOpen || _isWriting)
        {
            return;
        }

        _isWriting = true;
        try
        {
            var request = new MakePointsListOfficialRequest { Id = Id, Official = new PointsListVersionInput { Version = _version } };
            var result = await ApiExecutor.ExecuteAsync(ApiName, "MakePointsListOfficial",
                ct => SeriesApi.MakePointsListOfficialAsync(Id, request, ct));

            _isPointsOfficialOpen = false;
            var outcome = await SettleWriteAsync(result, "Point List Official", SeriesDisplay.PointsListOfficialMessage);
            if (outcome == WriteOutcome.Failed)
            {
                ToastService.Show("Mark Official Failed", result.FirstError.Description, NotifySeverity.Error);
            }
        }
        finally
        {
            _isPointsOfficialOpen = false;
            _isWriting = false;
        }
    }

    // ---- Recompute ----

    /// <summary>Runs at once when nothing Official is in range; otherwise asks first.</summary>
    private async Task StartPointsRecomputeAsync()
    {
        if (_isWriting || _advancement is null)
        {
            return;
        }

        var order = _advancement.LastQualifyingOrder + 1;
        var official = _advancement.OfficialOrdersFrom(order);
        var includesList = PointsList?.Status == StageStatuses.Official;

        if (official.Count == 0 && !includesList)
        {
            await RecomputePointsListAsync(RecomputeMode.Run);
            return;
        }

        _recomputeTarget = new RecomputeTarget(null, order, official, includesList);
    }

    private async Task RecomputePointsListAsync(RecomputeMode mode)
    {
        if (_isWriting)
        {
            return;
        }

        _isWriting = true;
        try
        {
            var request = new RecomputePointsListRequest
            {
                Id = Id,
                Recomputation = new RecomputeSeriesAdvancementInput { Version = _version, ConfirmResetOfficial = mode == RecomputeMode.ConfirmResetOfficial },
            };

            var result = await ApiExecutor.ExecuteAsync(ApiName, "RecomputePointsList",
                ct => SeriesApi.RecomputePointsListAsync(Id, request, ct));

            _recomputeTarget = null;
            var outcome = await SettleWriteAsync(result, "Recomputed", SeriesDisplay.PointsListRecomputedMessage);

            if (outcome == WriteOutcome.Failed)
            {
                ToastService.Show("Recompute Failed", result.FirstError.Description, NotifySeverity.Error);
            }
            else if (outcome == WriteOutcome.Conflict && _advancement is not null)
            {
                // Something became official since the page loaded: ask again with the fresh list.
                var order = _advancement.LastQualifyingOrder + 1;
                var official = _advancement.OfficialOrdersFrom(order);
                var includesList = PointsList?.Status == StageStatuses.Official;
                if (official.Count > 0 || includesList)
                {
                    _recomputeTarget = new RecomputeTarget(null, order, official, includesList);
                }
            }
        }
        finally
        {
            _isWriting = false;
        }
    }

    // ---- Add and Clear ----

    private void OpenAddToPointsList()
    {
        if (_isWriting || !_canManage)
        {
            return;
        }

        _pointsOverrideTarget = new PointsOverrideTarget(OverrideKinds.Add, null);
    }

    private void OpenClearFromPointsList(PointsListEntryViewModel entry)
    {
        if (!_isWriting && _canManage)
        {
            _pointsOverrideTarget = new PointsOverrideTarget(OverrideKinds.Clear, entry);
        }
    }

    private void ClosePointsOverride() => _pointsOverrideTarget = null;

    /// <summary>
    /// A 422 comes back to the dialog, which stays open. A 409 is handled here (toast and reload) and the dialog closes.
    /// Any other failure shows a toast and closes the dialog.
    /// </summary>
    private async Task<ErrorOr<Success>> SubmitPointsOverrideAsync(StageOverrideSubmission submission)
    {
        if (_pointsOverrideTarget is not { } target || _isWriting)
        {
            return Result.Success;
        }

        _isWriting = true;
        StateHasChanged();
        try
        {
            var isAdd = target.Kind == OverrideKinds.Add;
            var request = new CreatePointsListOverrideRequest
            {
                Id = Id,
                PointsListOverride = new CreatePointsListOverrideInput
                {
                    Kind = OverrideKinds.ToValue(target.Kind),
                    BowlerId = submission.BowlerId,
                    Points = submission.Points,
                    Reason = submission.Reason,
                    Version = _version,
                },
            };

            var created = await ApiExecutor.ExecuteAsync(ApiName, "CreatePointsListOverride",
                ct => SeriesApi.CreatePointsListOverrideAsync(Id, request, ct));

            ErrorOr<Success> result = created.IsError ? created.Errors : Result.Success;
            var successTitle = isAdd ? "Bowler Added" : "Bowler Cleared";
            var successMessage = isAdd ? SeriesDisplay.PointsListAddedMessage(submission.BowlerName) : SeriesDisplay.PointsListClearedMessage;

            var outcome = await SettleWriteAsync(result, successTitle, successMessage);
            if (outcome != WriteOutcome.Failed)
            {
                return Result.Success;
            }

            if (result.FirstError.Type == ErrorType.Validation)
            {
                return result;
            }

            ToastService.Show(isAdd ? "Add Bowler Failed" : "Clear Failed", result.FirstError.Description, NotifySeverity.Error);
            return Result.Success;
        }
        finally
        {
            _isWriting = false;
        }
    }

    // ---- Remove override ----

    private void OpenRemovePointsOverride(StageOverrideViewModel item)
    {
        if (!_isWriting && _canManage)
        {
            _pointsRemoveTarget = item;
        }
    }

    private void CancelPointsRemove()
    {
        if (!_isWriting)
        {
            _pointsRemoveTarget = null;
        }
    }

    private async Task ConfirmPointsRemoveAsync()
    {
        if (_pointsRemoveTarget is not { } item || _isWriting)
        {
            return;
        }

        _isWriting = true;
        try
        {
            var result = await ApiExecutor.ExecuteAsync(ApiName, "RemovePointsListOverride",
                ct => SeriesApi.RemovePointsListOverrideAsync(Id, item.OverrideId, _version, ct));

            _pointsRemoveTarget = null;
            var outcome = await SettleWriteAsync(result, "Override Removed", SeriesDisplay.OverrideRemovedMessage);
            if (outcome == WriteOutcome.Failed)
            {
                ToastService.Show("Remove Failed", result.FirstError.Description, NotifySeverity.Error);
            }
        }
        finally
        {
            _pointsRemoveTarget = null;
            _isWriting = false;
        }
    }
}