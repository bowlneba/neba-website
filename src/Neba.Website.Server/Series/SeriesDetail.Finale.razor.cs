using ErrorOr;

using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.MakeStageOfficial;
using Neba.Api.Contracts.Series.ReplaceFinalist;
using Neba.Website.Server.Notifications;

using Refit;

namespace Neba.Website.Server.Series;

/// <summary>The Series page's payout and Finale actions.</summary>
public partial class SeriesDetail
{
    private sealed record PayoutDialog(string StageId, PayoutAmountsFormModel Amounts);

    private bool _canManageFinale;
    private bool _canManagePayouts;
    private PayoutDialog? _payoutDialog;
    private string? _payoutDialogError;
    private bool _isDiscardPayoutsOpen;
    private PositionViewModel? _replaceTarget;

    /// <summary>The admin Finale panel shows once the Placement Round is Official.</summary>
    private bool ShowFinaleControls
        => _canView && _model?.Finale is not null && _advancement is { Finale: not null, IsPlacementOfficial: true };

    private string PayoutDialogMessage
    {
        get
        {
            if (_payoutDialog is not { } dialog)
            {
                return string.Empty;
            }

            // With no Finale, the first position this mark pays is the Champion.
            var champion = _advancement?.Finale is null && dialog.Amounts.Rows.Count > 0 ? dialog.Amounts.Rows[0].BowlerName : null;

            return SeriesDisplay.MarkPlacementMessage(champion, _canManagePayouts);
        }
    }

    /// <summary>The recompute would reset the Official Placement Round, which clears what hangs off it.</summary>
    private bool RecomputeClearsPlacement
        => _recomputeTarget is { } target
            && _advancement?.PlacementStage is { Status: StageStatuses.Official } placement
            && placement.Order >= target.Order;

    private bool HasPlacementCommitments
        => _advancement is { } advancement
            && (advancement.Paid.Count > 0
                || advancement.IsFinaleOfficial
                || advancement.Positions.Any(p => p.IsReplaced || p.FinalePosition is not null));

    // A Finale with no Placement tournament has nothing to run, so the panel only says why.
    private bool ShowFinaleNote
        => _canView && _model?.Finale is not null && _advancement is { Finale: not null, PlacementStage: null };

    private void ResetPayoutState()
    {
        _canManageFinale = false;
        _canManagePayouts = false;
        _payoutDialog = null;
        _isDiscardPayoutsOpen = false;
        _replaceTarget = null;
    }

    // ---- Mark official with payouts ----

    private void OpenPlacementPayouts(StageAdvancementViewModel stage)
    {
        _payoutDialogError = null;
        _payoutDialog = new PayoutDialog(stage.Id, PayoutAmountsFormModel.FromPrizes(
            _advancement!.Positions.Where(p => p.SettledBy == PayoutSteps.Placement)));
    }

    private void CancelPayoutDialog()
    {
        if (_isWriting)
        {
            return;
        }

        if (_payoutDialog?.Amounts.IsChanged == true)
        {
            _isDiscardPayoutsOpen = true; // typed overrides are not lost on a slip
            return;
        }

        _payoutDialog = null;
    }

    private void DiscardPayoutDialog()
    {
        _isDiscardPayoutsOpen = false;
        _payoutDialog = null;
    }

    private async Task ConfirmPayoutDialogAsync()
    {
        if (_payoutDialog is not { } dialog || _isWriting || dialog.Amounts.IsBlocked)
        {
            return;
        }

        var amounts = _canManagePayouts ? dialog.Amounts.ChangedAmounts() : null;
        var count = dialog.Amounts.Rows.Count;
        _payoutDialogError = null;
        _isWriting = true;
        try
        {
            var result = await MakePlacementOfficialAsync(dialog.StageId, amounts);
            var outcome = await SettleWriteAsync(result, "Tournament Official", SeriesDisplay.PlacementMarkedMessage(count));

            if (outcome == WriteOutcome.Failed && result.FirstError.Type == ErrorType.Validation)
            {
                _payoutDialogError = result.FirstError.Description;
                return;
            }

            if (outcome == WriteOutcome.Failed)
            {
                ToastService.Show("Mark Official Failed", result.FirstError.Description, NotifySeverity.Error);
            }
            else if (outcome == WriteOutcome.Saved)
            {
                _expandedStageIds.Add(dialog.StageId);
            }

            _payoutDialog = null;
        }
        finally
        {
            _isWriting = false;
        }
    }

    private Task<ErrorOr<Success>> MakePlacementOfficialAsync(string stageId, IReadOnlyList<SeriesPayoutAmountInput>? amounts)
    {
        var request = new MakeStageOfficialRequest
        {
            Id = Id,
            StageId = stageId,
            Official = new MakeStageOfficialInput { Version = _version, Amounts = amounts },
        };

        return ApiExecutor.ExecuteAsync(ApiName, "MakeStageOfficial", ct => SeriesApi.MakeStageOfficialAsync(Id, stageId, request, ct));
    }

    // ---- Dialog writes: a 422 stays in the dialog; a 409 toasts, reloads and closes ----

    private async Task<ErrorOr<Success>> SubmitDialogAsync(
        string operation, Func<CancellationToken, Task<IApiResponse>> call, string title, string message, string failTitle)
    {
        if (_isWriting)
        {
            return Result.Success;
        }

        _isWriting = true;
        StateHasChanged();
        try
        {
            var result = await ApiExecutor.ExecuteAsync(ApiName, operation, call);
            if (await SettleWriteAsync(result, title, message) != WriteOutcome.Failed)
            {
                return Result.Success;
            }

            if (result.FirstError.Type == ErrorType.Validation)
            {
                return result;
            }

            ToastService.Show(failTitle, result.FirstError.Description, NotifySeverity.Error);
            return Result.Success;
        }
        finally
        {
            _isWriting = false;
        }
    }

    // ---- Finalist replacement ----

    private void OpenReplace(PositionViewModel outgoing)
    {
        if (!_isWriting && _canManageFinale)
        {
            _replaceTarget = outgoing;
        }
    }

    private Task<ErrorOr<Success>> SubmitReplaceAsync(string incomingBowlerId)
    {
        var request = new ReplaceFinalistRequest
        {
            Id = Id,
            Replacement = new ReplaceFinalistInput
            {
                Version = _version,
                OutgoingBowlerId = _replaceTarget!.BowlerId,
                IncomingBowlerId = incomingBowlerId,
            },
        };
        return SubmitDialogAsync("ReplaceFinalist", ct => SeriesApi.ReplaceFinalistAsync(Id, request, ct),
            "Finalist Replaced", SeriesDisplay.FinalistReplacedMessage, "Replace Failed");
    }
}
