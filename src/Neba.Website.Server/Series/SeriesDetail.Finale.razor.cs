using ErrorOr;

using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.MakeStageOfficial;
using Neba.Website.Server.Notifications;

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

    private void ResetPayoutState()
    {
        _canManageFinale = false;
        _canManagePayouts = false;
        _payoutDialog = null;
        _isDiscardPayoutsOpen = false;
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
}
