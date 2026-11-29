using ErrorOr;

using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.EditPayouts;
using Neba.Api.Contracts.Series.MakeFinaleOfficial;
using Neba.Api.Contracts.Series.MakeStageOfficial;
using Neba.Api.Contracts.Series.ReplaceFinalist;
using Neba.Api.Contracts.Series.SetFinaleOrder;
using Neba.Website.Server.Notifications;

using Refit;

namespace Neba.Website.Server.Series;

/// <summary>The Series page's payout and Finale actions.</summary>
public partial class SeriesDetail
{
    private sealed record PayoutDialog(bool IsFinale, string? StageId, PayoutAmountsFormModel Amounts);

    private bool _canManageFinale;
    private bool _canManagePayouts;
    private PayoutDialog? _payoutDialog;
    private string? _payoutDialogError;
    private bool _isDiscardPayoutsOpen;
    private PositionViewModel? _replaceTarget;
    private bool _isOrderOpen;
    private PayoutAmountsFormModel? _editPayouts;
    private bool _isPlacementExpansionSet;
    private string? _defaultGroup;
    private readonly HashSet<string> _openGroups = [];

    private SeriesChampionViewModel? Champion => _advancers.Champion;

    private decimal? ChampionAmount
        => _advancers.Standings.FirstOrDefault(r => r.BowlerId == Champion?.BowlerId)?.Amount;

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

            // The first position a mark pays is the Champion: of the Finale, or of the Placement Round with no Finale.
            var first = dialog.Amounts.Rows.Count > 0 ? dialog.Amounts.Rows[0].BowlerName : string.Empty;
            if (dialog.IsFinale)
            {
                return SeriesDisplay.MarkFinaleMessage(first);
            }

            var message = SeriesDisplay.MarkPlacementMessage(_advancement?.Finale is null ? first : null);

            return _canManagePayouts ? message + SeriesDisplay.SplitTieHint : message;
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
        _isOrderOpen = false;
        _editPayouts = null;
        _isPlacementExpansionSet = false;
        _defaultGroup = null;
        _openGroups.Clear();
    }

    // Opens the group that matters when the state changes, and keeps whatever the viewer already opened.
    private void SyncStandingsGroups(IReadOnlyList<SeriesStandingViewModel> rows)
    {
        var key = rows.Count == 0 ? null : SeriesDisplay.DefaultStandingsGroup(rows);
        if (key is not null && key != _defaultGroup)
        {
            _openGroups.Add(key);
        }

        _defaultGroup = key;
    }

    private void ApplyPayoutView()
    {
        if (_advancement is not { PlacementStage: { } placement } advancement)
        {
            return;
        }

        SyncStandingsGroups(advancement.IsPlacementOfficial ? advancement.Standings() : []);

        var decided = advancement.IsFinaleOfficial || (advancement.Finale is null && advancement.IsPlacementOfficial);
        if (!_isPlacementExpansionSet && (placement.Status == StageStatuses.Computed || decided))
        {
            _expandedStageIds.Add(placement.Id);
        }

        _isPlacementExpansionSet = true;
    }

    private void ToggleGroup(string key)
    {
        if (!_openGroups.Remove(key))
        {
            _openGroups.Add(key);
        }
    }

    // ---- Mark official with payouts ----

    private void OpenPlacementPayouts(StageAdvancementViewModel stage)
    {
        _payoutDialogError = null;
        _payoutDialog = new PayoutDialog(false, stage.Id, PayoutAmountsFormModel.FromPrizes(
            _advancement!.Positions.Where(p => p.SettledBy == PayoutSteps.Placement)));
    }

    private void OpenFinalePayouts()
    {
        if (_isWriting || !_canMakeOfficial || _advancement is null)
        {
            return;
        }

        _payoutDialogError = null;
        _payoutDialog = new PayoutDialog(true, null, PayoutAmountsFormModel.FromPrizes(_advancement.Finalists));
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

        // Null in the request means "pay the prize fund as it stands".
        var amounts = _canManagePayouts && dialog.Amounts.ChangedAmounts() is { Count: > 0 } changed ? changed : null;
        var count = dialog.Amounts.Rows.Count;
        var placementId = _advancement?.PlacementStage?.Id;
        _payoutDialogError = null;
        _isWriting = true;
        try
        {
            var result = dialog.IsFinale
                ? await MakeFinaleOfficialAsync(amounts)
                : await MakePlacementOfficialAsync(dialog.StageId!, amounts);

            var outcome = await SettleWriteAsync(result,
                dialog.IsFinale ? "Finale Official" : "Tournament Official",
                dialog.IsFinale ? SeriesDisplay.FinaleMarkedMessage(count) : SeriesDisplay.PlacementMarkedMessage(count));

            if (outcome == WriteOutcome.Failed && result.FirstError.Type == ErrorType.Validation)
            {
                _payoutDialogError = result.FirstError.Description;
                return;
            }

            if (outcome == WriteOutcome.Failed)
            {
                ToastService.Show("Mark Official Failed", result.FirstError.Description, NotifySeverity.Error);
            }
            else if (outcome == WriteOutcome.Saved && placementId is not null)
            {
                _expandedStageIds.Add(placementId);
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

    private Task<ErrorOr<Success>> MakeFinaleOfficialAsync(IReadOnlyList<SeriesPayoutAmountInput>? amounts)
    {
        var request = new MakeFinaleOfficialRequest
        {
            Id = Id,
            Official = new MakeFinaleOfficialInput { Version = _version, Amounts = amounts },
        };
        return ApiExecutor.ExecuteAsync(ApiName, "MakeFinaleOfficial", ct => SeriesApi.MakeFinaleOfficialAsync(Id, request, ct));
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

    // ---- Saved payouts ----

    private void OpenEditPayouts()
    {
        if (!_isWriting && _canManagePayouts && _advancement is not null)
        {
            _editPayouts = PayoutAmountsFormModel.FromPaid(_advancement.Paid);
        }
    }

    private Task<ErrorOr<Success>> SubmitEditPayoutsAsync(IReadOnlyList<SeriesPayoutAmountInput> amounts)
    {
        var request = new EditPayoutsRequest { Id = Id, Payouts = new EditPayoutsInput { Version = _version, Amounts = amounts } };
        return SubmitDialogAsync("EditPayouts", ct => SeriesApi.EditPayoutsAsync(Id, request, ct),
            "Payouts Saved", SeriesDisplay.PayoutsSavedMessage, "Save Payouts Failed");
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

    // ---- Finale finishing order ----

    private void OpenOrder()
    {
        if (!_isWriting && _canManageFinale)
        {
            _isOrderOpen = true;
        }
    }

    private Task<ErrorOr<Success>> SubmitOrderAsync(IReadOnlyList<string> bowlerIds, FinaleOrderChange change)
    {
        var request = new SetFinaleOrderRequest
        {
            Id = Id,
            FinishingOrder = new SetFinaleOrderInput { Version = _version, BowlerIds = bowlerIds, ConfirmChangeOfficial = change == FinaleOrderChange.ChangeOfficial },
        };
        return SubmitDialogAsync("SetFinaleOrder", ct => SeriesApi.SetFinaleOrderAsync(Id, request, ct),
            "Order Saved", SeriesDisplay.OrderSavedMessage, "Save Order Failed");
    }
}