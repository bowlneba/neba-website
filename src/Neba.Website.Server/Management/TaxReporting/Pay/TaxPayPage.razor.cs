using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Humanizer;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.Bowlers.SearchBowlers;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;
using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Pay;

/// <summary>Tax Reporting &gt; Pay: what NEBA paid each person for work in a year, and the year's entry count.</summary>
public sealed partial class TaxPayPage : ComponentBase, IDisposable
{
    private const string ApiName = "TaxReporting";
    private const string ReopenedText = "Pay is open again. Mark it complete when you are done.";

    private enum LastYearState { Idle, Loading, Loaded, Failed }

    // Each load owns its token: a newer load cancels the older, and a cancelled answer is dropped.
    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _payWork;
    private CancellationTokenSource? _countWork;
    private CancellationTokenSource? _lastYearWork;
    private bool _isDisposed;

    private int? _year;
    private int? _outOfRangeYear;
    private bool _canEnter;

    private IReadOnlyCollection<TaxYearResponse>? _years;
    private EarningsLoadState _yearsState = EarningsLoadState.Loading;
    private TaxPayResponse? _pay;
    private EarningsLoadState _payState = EarningsLoadState.Loading;
    private TaxPayEntryCountResponse? _count;
    private EarningsLoadState _countState = EarningsLoadState.Loading;

    // Never saved, never dirty.
    private string _rate = string.Empty;

    private BowlerSearchResponse? _addBowler;
    private string _addText = string.Empty;
    private string? _addError;

    // Open editors by bowler id: the text, and the version the row had when the editor opened.
    private readonly Dictionary<string, string> _editTexts = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, uint> _editVersions = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _editErrors = [with(StringComparer.Ordinal)];

    // Last year's payees as blank rows. Page state only; nothing is stored until an amount is saved.
    private List<TaxPayStarter> _starters = [];
    private readonly Dictionary<string, string> _starterTexts = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _starterErrors = [with(StringComparer.Ordinal)];
    private LastYearState _lastYearState = LastYearState.Idle;
    private int? _lastYearFor;
    private int _lastYearPaid;
    private IReadOnlyList<TaxPayStarter> _lastYear = [];

    private bool _isSaving;
    private string? _notice;
    private string? _flash;
    private bool _warningOpen;
    private TaxPayAmountResponse? _removing;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ITaxReportingApi TaxReportingApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The tax year; absent means the Filing page's default (January to April opens on the year just ended).</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    private DateTimeOffset Now => TimeProvider.GetUtcNow();

    private string? HeaderText
        => _outOfRangeYear is null && _year is { } year ? TaxPayDisplay.HeaderText(year, _pay) : null;

    private IReadOnlyCollection<string> ExcludedIds()
        => _pay is null ? [] : [.. _pay.Amounts.Select(row => row.BowlerId)];

    private decimal? Suggested
        => _canEnter && TaxPayDisplay.ParseRate(_rate) is { } rate && _count is { TotalEntries: > 0 } counted
            ? TaxPayDisplay.Suggested(rate, counted.TotalEntries)
            : null;

    private IReadOnlyList<TaxPayTournamentEntryResponse> Gaps()
        => _count is null ? [] : [.. _count.Tournaments.Where(entry => entry.Gap is not null)];

    private int MarkedCount => _pay?.Amounts.Count(row => row.IsCountChanged) ?? 0;

    private bool HasWarnings => _count is { IsFinal: false } || _pay is { HasMarkedAmounts: true };

    private bool HasOpenInput
        => _editTexts.Count > 0 || IsDirty;

    // The rate is never dirty. An editor is dirty only when its text differs from the saved amount.
    private bool IsDirty
        => _addBowler is not null
            || !string.IsNullOrWhiteSpace(_addText)
            || _starterTexts.Values.Any(text => !string.IsNullOrWhiteSpace(text))
            || _editTexts.Any(pair => EditChanged(pair.Key, pair.Value));

    private string? CompleteBlockedReason
    {
        get
        {
            if (_count is null)
            {
                return _countState == EarningsLoadState.Failed ? "The entry count did not load." : "Wait for the entry count to load.";
            }

            if (HasOpenInput)
            {
                return "Save or cancel your open amounts first.";
            }

            return _isSaving ? "Wait for the save to finish." : null;
        }
    }

    private string RemoveMessage
    {
        get
        {
            if (_removing is null)
            {
                return string.Empty;
            }

            return _removing.ReturnStatus switch
            {
                var status when TaxPayDisplay.IsSent(status)
                    => "A 1099-NEC was already sent for this bowler. Removing the amount will mark it for correction.",
                TaxReturnStatusValues.Filing
                    => "A 1099-NEC is being sent for this bowler. If the IRS gets it, it will be marked for correction.",
                _ => "The bowler will not get a 1099-NEC for this year unless you add an amount again.",
            };
        }
    }

    private string LastYearText
        => "Last year " + "bowler".ToQuantity(_lastYearPaid, "N0", DisplayCulture.English)
            + (_lastYearPaid == 1 ? " was" : " were") + " paid.";

    // Nothing to start from: nobody was paid, or nobody who was paid can be chosen now.
    private string NoStartersText
        => _lastYearPaid == 0
            ? "Nobody was paid in " + TaxEarningsDisplay.YearText((_year ?? 0) - 1) + "."
            : "Nobody paid in " + TaxEarningsDisplay.YearText((_year ?? 0) - 1) + " can be added now.";

    // By value: "4800" is the same amount as the "4800.00" the editor opened with.
    private bool EditChanged(string bowlerId, string text)
        => _pay?.Amounts.FirstOrDefault(row => string.Equals(row.BowlerId, bowlerId, StringComparison.Ordinal)) is not { } saved
            || !TaxPayDisplay.TryParseAmount(text, out var amount, out _)
            || amount != saved.Amount;

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks",
        Justification = "Blazor supplies this task for the component to await.")]
    protected override async Task OnInitializedAsync()
    {
        var state = await AuthenticationState;
        _canEnter = (await Authorization.AuthorizeAsync(state.User, Permissions.EnterTaxPay.PolicyName)).Succeeded;
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        // On the way to another portal page, this one still hears the new address, with no parameters in it.
        if (!IsAtThisPage())
        {
            return Task.CompletedTask;
        }

        var year = Year ?? TaxFilingDisplay.DefaultYear(TimeProvider.GetUtcNow());

        if (!TaxEarningsDisplay.IsTaxYear(year))
        {
            ClearYear();
            _outOfRangeYear = year;
            return Task.CompletedTask;
        }

        _outOfRangeYear = null;

        if (year == _year)
        {
            return Task.CompletedTask;
        }

        ClearYear();
        _year = year;

        List<Task> work = [LoadPayAsync(), LoadCountAsync()];

        if (_years is null)
        {
            work.Add(LoadYearsAsync());
        }

        // Each load renders when it answers, so a slow count never holds up the list.
        return Task.WhenAll(work);
    }

    private bool IsAtThisPage()
        => string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, TaxPayModule.Route, StringComparison.OrdinalIgnoreCase);

    // The only navigation the page starts: the year picker.
    private void ChangeYear(int year) => Navigation.NavigateTo(TaxPayModule.Href(year));

    private Task ReloadAsync() => Task.WhenAll(LoadPayAsync(), LoadCountAsync());

    // After a save that may or may not have gone through. Open editors stay: a stale one gets a 409 on its next save.
    private Task ReloadAfterFailedSaveAsync()
    {
        _notice = null;
        return ReloadAsync();
    }

    private async Task LoadYearsAsync()
    {
        var token = Restart(ref _yearsWork);
        _yearsState = EarningsLoadState.Loading;

        var result = await Executor.ExecuteAsync(ApiName, "ListTaxYears", TaxReportingApi.ListTaxYearsAsync, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _years = result.IsError ? null : [.. result.Value.Items];
        _yearsState = result.IsError ? EarningsLoadState.Failed : EarningsLoadState.Loaded;
        ShowChanges();
    }

    // A reload keeps what is shown until the answer arrives.
    private async Task LoadPayAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _payWork);

        if (_pay is null)
        {
            _payState = EarningsLoadState.Loading;
        }

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxPay", ct => TaxReportingApi.GetTaxPayAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _payState = EarningsLoadState.Failed;
            ShowChanges();
            return;
        }

        _pay = result.Value;
        _payState = EarningsLoadState.Loaded;
        PruneStarters();
        PruneEditors();
        ShowChanges();

        await LoadLastYearIfNeededAsync();
    }

    private async Task LoadCountAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _countWork);

        if (_count is null)
        {
            _countState = EarningsLoadState.Loading;
        }

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxPayEntryCount", ct => TaxReportingApi.GetTaxPayEntryCountAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _countState = EarningsLoadState.Failed;
            ShowChanges();
            return;
        }

        _count = result.Value;
        _countState = EarningsLoadState.Loaded;
        ShowChanges();
    }

    // Read once for an empty year, so the page can say how many bowlers were paid before anyone presses Start.
    private async Task LoadLastYearIfNeededAsync()
    {
        if (!_canEnter || _year is not { } year || _pay is not { Amounts.Count: 0 }
            || _lastYearFor == year || year - 1 < TaxYearBounds.MinYear)
        {
            return;
        }

        await LoadLastYearAsync();
    }

    private async Task LoadLastYearAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _lastYearWork);
        _lastYearFor = year;
        _lastYearState = LastYearState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxPay", ct => TaxReportingApi.GetTaxPayAsync(year - 1, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _lastYearState = LastYearState.Failed;
            ShowChanges();
            return;
        }

        // Keeps ids and names only: no amount and no version leave this method.
        _lastYearPaid = result.Value.Amounts.Count;
        _lastYear =
        [
            .. result.Value.Amounts
                .Where(row => row.CanBeChosen)
                .OrderBy(row => row.BowlerName, StringComparer.OrdinalIgnoreCase)
                .Select(row => new TaxPayStarter(row.BowlerId, row.BowlerName)),
        ];
        _lastYearState = LastYearState.Loaded;
        ShowChanges();
    }

    private void StartFromLastYear()
    {
        if (!_canEnter || _pay is null)
        {
            return;
        }

        var have = _pay.Amounts.Select(row => row.BowlerId).ToHashSet(StringComparer.Ordinal);
        _starters = [.. _lastYear.Where(starter => !have.Contains(starter.BowlerId))];
        _starterTexts.Clear();
        _starterErrors.Clear();
    }

    // A bowler who now has an amount is no longer a starter.
    private void PruneStarters()
    {
        if (_pay is null || _starters.Count == 0)
        {
            return;
        }

        var have = _pay.Amounts.Select(row => row.BowlerId).ToHashSet(StringComparer.Ordinal);

        foreach (var gone in _starters.Where(starter => have.Contains(starter.BowlerId)).ToList())
        {
            _starters.Remove(gone);
            _starterTexts.Remove(gone.BowlerId);
            _starterErrors.Remove(gone.BowlerId);
        }
    }

    // An editor whose row is gone (someone else removed it) has nothing to show it or cancel it.
    private void PruneEditors()
    {
        if (_pay is null)
        {
            return;
        }

        var have = _pay.Amounts.Select(row => row.BowlerId).ToHashSet(StringComparer.Ordinal);

        foreach (var gone in _editTexts.Keys.Where(id => !have.Contains(id)).ToList())
        {
            DropEditor(gone);
        }
    }

    private void SetRate(string text) => _rate = text;

    // Add form.
    private void PickBowler(BowlerSearchResponse bowler) => _addBowler = bowler;

    private void ClearBowler() => _addBowler = null;

    private void SetAddText(string text)
    {
        _addText = text;
        _addError = null;
    }

    private void UseSuggestedForAdd()
    {
        if (Suggested is { } amount)
        {
            SetAddText(TaxPayDisplay.AmountText(amount));
        }
    }

    private Task AddAsync()
    {
        if (_addBowler is not { } bowler || _isSaving || !_canEnter)
        {
            return Task.CompletedTask;
        }

        if (!TaxPayDisplay.TryParseAmount(_addText, out var amount, out var problem))
        {
            _addError = problem;
            return Task.CompletedTask;
        }

        _addError = null;

        // An add sends no version.
        return SaveAmountAsync(bowler.BowlerId, amount, null, () =>
        {
            _addBowler = null;
            _addText = string.Empty;
        });
    }

    // Edit in place.
    private void StartEdit(TaxPayAmountResponse row)
    {
        if (!_canEnter || _isSaving)
        {
            return;
        }

        _editTexts[row.BowlerId] = TaxPayDisplay.AmountText(row.Amount);
        _editVersions[row.BowlerId] = row.Version;
        _editErrors.Remove(row.BowlerId);
    }

    private void SetEditText(AmountChange change)
    {
        _editTexts[change.BowlerId] = change.Text;
        _editErrors.Remove(change.BowlerId);
    }

    private void UseSuggestedForEdit(string bowlerId)
    {
        if (Suggested is { } amount && _editTexts.ContainsKey(bowlerId))
        {
            SetEditText(new AmountChange(bowlerId, TaxPayDisplay.AmountText(amount)));
        }
    }

    private void CancelEdit(string bowlerId) => DropEditor(bowlerId);

    private void DropEditor(string bowlerId)
    {
        _editTexts.Remove(bowlerId);
        _editVersions.Remove(bowlerId);
        _editErrors.Remove(bowlerId);
    }

    private Task SaveEditAsync(TaxPayAmountResponse row)
    {
        if (_isSaving || !_editTexts.TryGetValue(row.BowlerId, out var text)
            || !_editVersions.TryGetValue(row.BowlerId, out var version))
        {
            return Task.CompletedTask;
        }

        if (!TaxPayDisplay.TryParseAmount(text, out var amount, out var problem))
        {
            _editErrors[row.BowlerId] = problem ?? string.Empty;
            return Task.CompletedTask;
        }

        _editErrors.Remove(row.BowlerId);

        // The version the row had when the editor opened, so another person's change in between is a 409.
        return SaveAmountAsync(row.BowlerId, amount, version, () => DropEditor(row.BowlerId));
    }

    // Starter rows.
    private void SetStarterText(AmountChange change)
    {
        _starterTexts[change.BowlerId] = change.Text;
        _starterErrors.Remove(change.BowlerId);
    }

    private void UseSuggestedForStarter(string bowlerId)
    {
        if (Suggested is { } amount)
        {
            SetStarterText(new AmountChange(bowlerId, TaxPayDisplay.AmountText(amount)));
        }
    }

    private void SkipStarter(string bowlerId)
    {
        _starters.RemoveAll(starter => string.Equals(starter.BowlerId, bowlerId, StringComparison.Ordinal));
        _starterTexts.Remove(bowlerId);
        _starterErrors.Remove(bowlerId);
    }

    private Task SaveStarterAsync(TaxPayStarter starter)
    {
        if (_isSaving)
        {
            return Task.CompletedTask;
        }

        _starterTexts.TryGetValue(starter.BowlerId, out var text);

        if (!TaxPayDisplay.TryParseAmount(text, out var amount, out var problem))
        {
            _starterErrors[starter.BowlerId] = problem ?? string.Empty;
            return Task.CompletedTask;
        }

        // A starter becomes a payee only now, so this save is an add.
        return SaveAmountAsync(starter.BowlerId, amount, null, () => SkipStarter(starter.BowlerId));
    }

    private Task SaveAmountAsync(string bowlerId, decimal amount, uint? version, Action onSaved)
    {
        if (_year is not { } year)
        {
            return Task.CompletedTask;
        }

        var request = new SetTaxPayAmountRequest
        {
            Year = year,
            BowlerId = bowlerId,
            Pay = new SetTaxPayAmountInput { Amount = amount, ExpectedVersion = version },
        };

        return WriteAsync(
            ct => Executor.ExecuteAsync(
                ApiName, "SetTaxPayAmount", c => TaxReportingApi.SetTaxPayAmountAsync(year, bowlerId, request, c), ct),
            saved =>
            {
                onSaved();

                // No name, no amount.
                Toasts.Show("Saved", "The amount was saved.", NotifySeverity.Success);

                if (saved.YearReopened)
                {
                    _flash = ReopenedText;
                }

                // The count too: the server stored the amount against today's total.
                return ReloadAsync();
            });
    }

    // Remove.
    private void AskRemove(TaxPayAmountResponse row)
    {
        if (_canEnter && !_isSaving)
        {
            _removing = row;
        }
    }

    private Task RemoveAsync()
    {
        // Closed first. The version is the one the row had when Remove was pressed.
        var row = _removing;
        _removing = null;

        if (row is null || _year is not { } year)
        {
            return Task.CompletedTask;
        }

        // The answer to a removal says nothing about the year, so this is read before it.
        var wasComplete = _pay is { IsComplete: true };

        return WriteAsync(
            ct => Executor.ExecuteAsync(
                ApiName, "RemoveTaxPayAmount",
                c => TaxReportingApi.RemoveTaxPayAmountAsync(year, row.BowlerId, row.Version, c), ct),
            _ =>
            {
                DropEditor(row.BowlerId);
                Toasts.Show("Removed", "The amount was removed.", NotifySeverity.Success);

                if (wasComplete)
                {
                    _flash = ReopenedText;
                }

                return ReloadAsync();
            });
    }

    // Mark complete. The page works out the warnings itself: it sends false when it sees none, true after the dialog.
    private Task MarkCompleteAsync()
    {
        if (_isSaving || _pay is null || CompleteBlockedReason is not null)
        {
            return Task.CompletedTask;
        }

        if (HasWarnings)
        {
            _warningOpen = true;
            return Task.CompletedTask;
        }

        return SendCompleteAsync(acknowledgeWarnings: false);
    }

    private Task ConfirmWarningAsync()
    {
        _warningOpen = false;
        return SendCompleteAsync(acknowledgeWarnings: true);
    }

    private Task SendCompleteAsync(bool acknowledgeWarnings)
    {
        if (_year is not { } year)
        {
            return Task.CompletedTask;
        }

        var request = new MarkTaxPayCompleteRequest
        {
            Year = year,
            Completion = new MarkTaxPayCompleteInput { AcknowledgeWarnings = acknowledgeWarnings },
        };

        return WriteAsync(
            ct => Executor.ExecuteAsync(
                ApiName, "MarkTaxPayComplete", c => TaxReportingApi.MarkTaxPayCompleteAsync(year, request, c), ct),
            _ =>
            {
                Toasts.Show("Pay complete", "Pay for " + TaxEarningsDisplay.YearText(year) + " is marked complete.", NotifySeverity.Success);
                return LoadPayAsync();
            });
    }

    // One write at a time. The page never resends a failed write on its own.
    private async Task WriteAsync<T>(Func<CancellationToken, Task<ErrorOr<T>>> send, Func<T, Task> onDone)
    {
        if (_isSaving || !_canEnter)
        {
            return;
        }

        _isSaving = true;
        _notice = null;
        _flash = null;
        var year = _year;

        // Not cancelled: the API may already have saved when the person leaves.
        var result = await send(CancellationToken.None);

        if (_isDisposed || _year != year)
        {
            return;
        }

        // Busy until the reload answers: an Edit or Remove before that would take the old row version.
        if (!result.IsError)
        {
            await onDone(result.Value);
            EndSave(year);
            return;
        }

        // Any 409 (changed, already there, warnings, a race) reloads both reads and drops open editors.
        if (result.FirstError.Type == ErrorType.Conflict)
        {
            await ReloadAfterConflictAsync();
            EndSave(year);
            return;
        }

        EndSave(year);
        _notice = TaxPayDisplay.ErrorText(result.FirstError);
    }

    // A year change already cleared the flag, and the new year may have its own save running.
    private void EndSave(int? year)
    {
        if (_year == year)
        {
            _isSaving = false;
        }
    }

    private async Task ReloadAfterConflictAsync()
    {
        ClearEditors();
        _warningOpen = false;

        await Task.WhenAll(LoadPayAsync(), LoadCountAsync());

        _notice = TaxPayDisplay.ChangedText;
    }

    private void ClearEditors()
    {
        _addBowler = null;
        _addText = string.Empty;
        _addError = null;
        _editTexts.Clear();
        _editVersions.Clear();
        _editErrors.Clear();
    }

    private void ClearYear()
    {
        Stop(ref _payWork);
        Stop(ref _countWork);
        Stop(ref _lastYearWork);
        _year = null;
        _pay = null;
        _payState = EarningsLoadState.Loading;
        _count = null;
        _countState = EarningsLoadState.Loading;
        _lastYearFor = null;
        _lastYear = [];
        _lastYearPaid = 0;
        _lastYearState = LastYearState.Idle;
        _starters = [];
        _starterTexts.Clear();
        _starterErrors.Clear();
        ClearEditors();
        _rate = string.Empty;
        _notice = null;
        _flash = null;
        _removing = null;
        _warningOpen = false;
        _isSaving = false;
    }

    private void ShowChanges()
    {
        if (!_isDisposed)
        {
            StateHasChanged();
        }
    }

    private static CancellationToken Restart(ref CancellationTokenSource? source)
    {
        Stop(ref source);
        source = new CancellationTokenSource();
        return source.Token;
    }

    private static void Stop(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        Stop(ref _yearsWork);
        Stop(ref _payWork);
        Stop(ref _countWork);
        Stop(ref _lastYearWork);
    }
}