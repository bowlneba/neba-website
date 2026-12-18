using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Website.Server.Account.TwoFactor;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Filing;

/// <summary>Tax Reporting &gt; 1099 Filing: review, prepare and file a year's 1099-MISC returns.</summary>
public sealed partial class TaxFilingPage : ComponentBase, IDisposable
{
    private const string ApiName = "TaxReporting";
    private const string ReadinessPanelId = "filing-readiness";
    private static readonly TimeSpan PollEvery = TimeSpan.FromSeconds(3);

    private sealed record Confirmation(string Title, string Message, string Label, string ButtonClass, Func<Task> Run);

    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _readinessWork;
    private CancellationTokenSource? _reviewWork;
    private CancellationTokenSource? _poll;
    private bool _isDisposed;

    private int? _year;
    private int? _outOfRangeYear;
    private bool _canFile;
    private bool _canViewAddresses;

    private IReadOnlyCollection<TaxYearResponse>? _years;
    private EarningsLoadState _yearsState = EarningsLoadState.Loading;
    private TaxYearReadinessResponse? _readiness;
    private EarningsLoadState _readinessState = EarningsLoadState.Loading;
    private bool _readinessOpen;

    private FilingReviewResponse? _review;
    private bool _loadFailed;
    private Dictionary<string, FilingReturnResponse> _latest = [with(StringComparer.Ordinal)];
    private IReadOnlyList<FilingReturnResponse> _drafts = [];
    private IReadOnlyList<FilingReturnResponse> _sent = [];

    // Null until a review loads, so the default is chosen from data.
    private FilingStage? _chosenStage;
    private FilingStage Stage => _chosenStage ?? FilingStage.Prepare;

    private readonly Dictionary<string, string> _reasons = [with(StringComparer.Ordinal)];
    private readonly HashSet<string> _reasonErrors = [with(StringComparer.Ordinal)];

    private string? _watching;
    private string _watchKind = TaxFilingKindValues.Prepare;
    private int _watchTotal;
    private int _done;
    private string? _summary;
    private bool _summaryHasErrors;

    private bool _isBusy;
    private string? _notice;
    private Confirmation? _confirm;
    private bool _isFileConfirmOpen;
    private string _activity = "This action";
    private string _verb = "continue";
    private RecentCodeGate? _gate;

    private string _form = TaxFormValues.Misc1099;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ITaxReportingApi TaxReportingApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The tax year; absent means the page's default.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    /// <summary>The form, a <see cref="TaxFormValues"/> value. Absent or unknown means 1099-MISC.</summary>
    [SupplyParameterFromQuery(Name = "form")]
    public string? Form { get; set; }

    private bool IsNec => TaxFilingDisplay.IsNec(_form);

    private string? HeaderText
        => _outOfRangeYear is null && _year is { } year
            ? TaxFilingDisplay.FormName(_form) + " for tax year " + TaxEarningsDisplay.YearText(year)
            : null;

    private DateOnly Today => TaxFilingDisplay.EasternDate(TimeProvider.GetUtcNow());

    private bool IsRunning => _watching is not null;

    private int PreparedCount => _drafts.Count(row => row.Status == TaxReturnStatusValues.Prepared);

    private int OutOfDateCount => _drafts.Count(row => row.IsOutOfDate);

    private int FailedReadyCount
        => _review?.Candidates.Concat(_review.Blocked).Count(row => _latest.TryGetValue(row.BowlerId, out var latest)
            && TaxFilingDisplay.IsFailed(latest.Status)) ?? 0;

    private bool IsNobody
        => _review is { Candidates.Count: 0, Blocked.Count: 0, LeftOut.Count: 0, Returns.Count: 0 } && !IsRunning;

    private bool IsDirty
        => _review?.Candidates.Any(row => row.NeedsReason
            && !string.IsNullOrWhiteSpace(_reasons.GetValueOrDefault(row.BowlerId))) == true;

    // An unknown result stops being news once no return is waiting on it.
    private string? FailureText
        => _review?.LatestFiling is { State: TaxFilingStateValues.Failed } filing
            && (filing.FailureCode != TaxFilingFailureValues.ResultUnknown
                || _review.Returns.Any(row => row.Status is TaxReturnStatusValues.Filing or TaxReturnStatusValues.Preparing))
            ? TaxFilingDisplay.FailureText(filing.FailureCode, filing.Kind)
            : null;

    private string? NotReadyReason
    {
        get
        {
            if (_review is not { IsReady: false } || _year is not { } year)
            {
                return null;
            }

            // 1099-NEC is ready when the year's pay is marked complete. Year readiness is 1099-MISC only.
            if (IsNec)
            {
                return "Pay is not marked complete.";
            }

            var failing = _readiness is null ? 0 : TaxEarningsDisplay.BlockingCount(_readiness);
            var start = TaxEarningsDisplay.YearText(year) + " is not ready";

            return failing switch
            {
                0 => start + " to file.",
                1 => start + ": 1 check fails.",
                _ => start + ": " + TaxEarningsDisplay.Number(failing) + " checks fail.",
            };
        }
    }

    private string? RunningReason => IsRunning ? "Wait for the current action to finish." : null;

    private string? PrepareBlockedReason
        => NotReadyReason
            ?? (_review is { IsPrepareOpen: false } ? "Preparing opens January 1." : null)
            ?? RunningReason
            ?? (_review is { Candidates.Count: 0 } ? "There is no one to prepare." : null);

    private string? FileBlockedReason
    {
        get
        {
            return OutOfDateReason(OutOfDateCount)
                ?? NotReadyReason
                ?? RunningReason
                ?? (PreparedCount == 0 ? "There are no drafts to send." : null);
        }
    }

    private static string? OutOfDateReason(int stale)
        => stale switch
        {
            0 => null,
            1 => TaxFilingDisplay.Drafts(stale) + " is out of date. Discard it and prepare again.",
            _ => TaxFilingDisplay.Drafts(stale) + " are out of date. Discard them and prepare again.",
        };

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks",
        Justification = "Blazor supplies this task for the component to await.")]
    protected override async Task OnInitializedAsync()
    {
        var state = await AuthenticationState;
        _canFile = (await Authorization.AuthorizeAsync(state.User, Permissions.FileTaxReturns.PolicyName)).Succeeded;
        _canViewAddresses = (await Authorization.AuthorizeAsync(state.User, Permissions.ViewBowlerAddresses.PolicyName)).Succeeded;
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        // On the way to another portal page, this one still hears the new address, with no parameters in it.
        if (!string.Equals(
                Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, TaxFilingModule.Route, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        var year = Year ?? TaxFilingDisplay.DefaultYear(TimeProvider.GetUtcNow());

        var form = Form is not null && TaxFormValues.All.Contains(Form, StringComparer.Ordinal) ? Form : TaxFormValues.Misc1099;

        if (!TaxEarningsDisplay.IsTaxYear(year))
        {
            ClearKey();
            _form = form;
            _outOfRangeYear = year;
            return Task.CompletedTask;
        }

        _outOfRangeYear = null;

        // The load key is (year, form).
        if (year == _year && string.Equals(form, _form, StringComparison.Ordinal))
        {
            return Task.CompletedTask;
        }

        ClearKey();
        _year = year;
        _form = form;

        List<Task> work = [LoadReviewAsync()];

        // Year readiness is a 1099-MISC check; NEC readiness comes with the review (IsReady).
        if (!IsNec)
        {
            work.Add(LoadReadinessAsync());
        }

        if (_years is null)
        {
            work.Add(LoadYearsAsync());
        }

        return Task.WhenAll(work);
    }

    private void ChangeYear(int year) => Navigation.NavigateTo(TaxFilingModule.Href(year, _form));

    private void ChangeForm(string form) => Navigation.NavigateTo(TaxFilingModule.Href(_year, form));

    private void ToggleReadiness() => _readinessOpen = !_readinessOpen;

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

    private async Task LoadReadinessAsync()
    {
        if (_year is not { } year || IsNec)
        {
            return;
        }

        var token = Restart(ref _readinessWork);
        _readinessState = EarningsLoadState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxYearReadiness", ct => TaxReportingApi.GetTaxYearReadinessAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _readiness = result.IsError ? null : result.Value;
        _readinessState = result.IsError ? EarningsLoadState.Failed : EarningsLoadState.Loaded;
        ShowChanges();
    }

    // A reload keeps what is shown until the answer arrives.
    private async Task LoadReviewAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _reviewWork);
        _loadFailed = false;
        var form = _form;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetFilingReview", ct => TaxReportingApi.GetFilingReviewAsync(year, form, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _loadFailed = true;
            ShowChanges();
            return;
        }

        Apply(result.Value);
        ShowChanges();
    }

    private void Apply(FilingReviewResponse review)
    {
        _review = review;
        _latest = review.Returns.ToDictionary(row => row.BowlerId, StringComparer.Ordinal);

        _drafts = [.. review.Returns.Where(row =>
            row.Status is TaxReturnStatusValues.Prepared or TaxReturnStatusValues.Preparing)];

        // A rejected or errored bowler who is back in Prepare is shown there only.
        var inPrepare = review.Candidates.Concat(review.Blocked).Select(row => row.BowlerId).ToHashSet(StringComparer.Ordinal);

        _sent = [.. review.Returns.Where(row =>
            row.Status is TaxReturnStatusValues.Filing or TaxReturnStatusValues.Filed or TaxReturnStatusValues.Accepted
            || (TaxFilingDisplay.IsFailed(row.Status) && !inPrepare.Contains(row.BowlerId)))];

        var latest = review.LatestFiling;
        var isLatestRunning = latest?.State is TaxFilingStateValues.Queued or TaxFilingStateValues.Running;

        if (isLatestRunning && _watching != latest!.FilingId)
        {
            Watch(latest.FilingId, latest.Kind, total: 0);
        }

        _chosenStage ??= DefaultStage(review);
    }

    private FilingStage DefaultStage(FilingReviewResponse review)
    {
        return review switch
        {
            _ when PreparedCount > 0 => FilingStage.CheckAndFile,
            { Candidates.Count: 0 } when _sent.Count > 0 && !IsRunning => FilingStage.FollowUp,
            _ => FilingStage.Prepare,
        };
    }

    private void Watch(string filingId, string kind, int total)
    {
        Stop(ref _poll);
        _watching = filingId;
        _watchKind = kind;
        _watchTotal = total;
        _done = 0;
        _summary = null;
        _poll = new CancellationTokenSource();
        _ = PollAsync(filingId, _poll.Token);
    }

    private async Task PollAsync(string filingId, CancellationToken token)
    {
        try
        {
            using var timer = new PeriodicTimer(PollEvery, TimeProvider);

            while (await timer.WaitForNextTickAsync(token))
            {
                await InvokeAsync(() => PollOnceAsync(filingId, token));
            }
        }
        catch (OperationCanceledException)
        {
            // The filing finished, the year changed or the page closed.
        }
    }

    private async Task PollOnceAsync(string filingId, CancellationToken token)
    {
        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxFiling", ct => TaxReportingApi.GetTaxFilingAsync(filingId, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            // A missed poll is tried again; a missing filing is not.
            if (result.FirstError.Type == ErrorType.NotFound)
            {
                await FinishWatchingAsync(null);
            }

            return;
        }

        var filing = result.Value;
        _watchKind = filing.Kind;
        _watchTotal = filing.ReturnCount;
        _done = Done(filing);

        if (filing.State is TaxFilingStateValues.Completed or TaxFilingStateValues.Failed)
        {
            await FinishWatchingAsync(filing);
            return;
        }

        ShowChanges();
    }

    private static int Done(TaxFilingResponse filing)
        => filing.Returns.Count(row => filing.Kind == TaxFilingKindValues.File
            ? row.Status is not (TaxReturnStatusValues.Prepared or TaxReturnStatusValues.Filing)
            : row.Status != TaxReturnStatusValues.Preparing);

    private Task FinishWatchingAsync(TaxFilingResponse? filing)
    {
        _watching = null;
        Stop(ref _poll);

        // A failed filing's message comes from the reloaded review's latest filing.
        if (filing is { State: TaxFilingStateValues.Completed })
        {
            var errors = filing.Returns.Count(row => TaxFilingDisplay.IsFailed(row.Status));
            var isFile = filing.Kind == TaxFilingKindValues.File;
            var verb = isFile ? "filed" : "prepared";

            // A draft dropped before it was sent, or one not yet allowed to go, is neither done nor in error.
            var done = filing.Returns.Count(row => isFile
                ? row.Status is TaxReturnStatusValues.Filed or TaxReturnStatusValues.Accepted
                : row.Status == TaxReturnStatusValues.Prepared);
            var left = filing.ReturnCount - done - errors;

            _summaryHasErrors = errors > 0 || left > 0;
            _summary = TaxEarningsDisplay.Number(done) + " " + verb
                + (errors > 0 ? ", " + TaxEarningsDisplay.Number(errors) + " had errors" : string.Empty)
                + (left > 0 ? ", " + TaxEarningsDisplay.Number(left) + " not " + verb : string.Empty)
                + ".";
        }

        _chosenStage = null;
        return LoadReviewAsync();
    }

    private void SetReason(ReasonChange change)
    {
        _reasons[change.BowlerId] = change.Text;
        _reasonErrors.Remove(change.BowlerId);
    }

    private Task PrepareAsync()
    {
        if (_review is null || _year is not { } year || PrepareBlockedReason is not null)
        {
            return Task.CompletedTask;
        }

        var needed = _review.Candidates.Where(row => row.NeedsReason).Select(row => row.BowlerId).ToList();

        _reasonErrors.Clear();
        _reasonErrors.UnionWith(needed.Where(id => string.IsNullOrWhiteSpace(_reasons.GetValueOrDefault(id))));

        if (_reasonErrors.Count > 0)
        {
            return Task.CompletedTask;
        }

        // Built once, so the run after a two-factor code sends the same request.
        var form = _form;
        var request = new PrepareTaxReturnsRequest
        {
            Year = year,
            Form = form,
            Preparation = new()
            {
                OverrideReasons = [.. needed.Select(id => new OverrideReasonInput { BowlerId = id, Reason = _reasons[id].Trim() })],
            },
        };

        return ActAsync(
            "Preparing returns", "prepare",
            token => Executor.ExecuteAsync(
                ApiName, "PrepareTaxReturns", ct => TaxReportingApi.PrepareTaxReturnsAsync(year, form, request, ct), token),
            response =>
            {
                // Sent, so nothing typed is left to lose.
                _reasons.Clear();
                Watch(response.FilingId, TaxFilingKindValues.Prepare, response.ReturnCount);
            });
    }

    private Task FileAsync()
    {
        _isFileConfirmOpen = false;

        if (_year is not { } year || FileBlockedReason is not null)
        {
            return Task.CompletedTask;
        }

        var count = PreparedCount;
        var form = _form;
        var request = new FileTaxReturnsRequest
        {
            Year = year,
            Form = form,
            Transmission = new() { ExpectedCount = count },
        };

        return ActAsync(
            "Filing", "file",
            token => Executor.ExecuteAsync(
                ApiName, "FileTaxReturns", ct => TaxReportingApi.FileTaxReturnsAsync(year, form, request, ct), token),
            response => Watch(response.FilingId, TaxFilingKindValues.File, count));
    }

    private void AskDiscard(FilingReturnResponse row)
        => _confirm = new(
            "Discard this draft?", "It is removed from TaxBandits. The bowler can be prepared again.",
            "Discard draft", "neba-btn-danger",
            () => ActAsync(
                "Discarding a draft", "discard",
                token => Executor.ExecuteAsync(
                    ApiName, "DiscardTaxReturn", ct => TaxReportingApi.DiscardTaxReturnAsync(row.ReturnId, ct), token),
                _ => Toasts.Show("Discarded", "The draft was discarded.", NotifySeverity.Success)));

    private void AskDiscardAll()
    {
        if (_year is not { } year)
        {
            return;
        }

        var form = _form;
        _confirm = new(
            "Discard all " + TaxFilingDisplay.Drafts(PreparedCount) + "?",
            "They are removed from TaxBandits. Nothing has been sent.",
            "Discard all drafts", "neba-btn-danger",
            () => ActAsync(
                "Discarding drafts", "discard",
                token => Executor.ExecuteAsync(
                    ApiName, "DiscardTaxReturnDrafts",
                    ct => TaxReportingApi.DiscardTaxReturnDraftsAsync(year, form, ct), token),
                _ => Toasts.Show("Discarded", "The drafts were discarded.", NotifySeverity.Success)));
    }

    private void AskMail(FilingReturnResponse row)
        => _confirm = new(
            "Mail a paper copy?", "TaxBandits charges for each mailed copy. It goes to the address on the return.",
            "Mail a copy", "neba-btn-primary",
            () => ActAsync(
                "Ordering a mailed copy", "order the copy",
                token => Executor.ExecuteAsync(
                    ApiName, "OrderMailedCopy", ct => TaxReportingApi.OrderMailedCopyAsync(row.ReturnId, ct), token),
                _ => Toasts.Show("Mail ordered", "A mailed copy is ordered.", NotifySeverity.Success)));

    private void AskCorrected(FilingReturnResponse row)
        => _confirm = new(
            "Mark this return corrected?", "Do this only after you have filed the correction in TaxBandits.",
            "Marked corrected", "neba-btn-primary",
            () => ActAsync(
                "Marking a return corrected", "mark it corrected",
                token => Executor.ExecuteAsync(
                    ApiName, "MarkTaxReturnCorrected",
                    ct => TaxReportingApi.MarkTaxReturnCorrectedAsync(row.ReturnId, ct), token),
                _ => Toasts.Show("Saved", "Marked as corrected.", NotifySeverity.Success)));

    private Task ConfirmAsync()
    {
        var confirm = _confirm;

        // Closed first, so the code prompt is not under it.
        _confirm = null;
        return confirm?.Run() ?? Task.CompletedTask;
    }

    // The API decides whether the last two-factor code is recent enough; the gate asks only when it refuses.
    private async Task ActAsync<T>(
        string activity, string verb, Func<CancellationToken, Task<ErrorOr<T>>> send, Action<T> onDone)
    {
        if (_isBusy || _gate is null)
        {
            return;
        }

        _isBusy = true;
        _activity = activity;
        _verb = verb;
        _notice = null;
        _summary = null;
        var year = _year;
        var form = _form;

        // Not cancelled: TaxBandits may already have acted when the person leaves.
        var result = await _gate.RunAsync(send, CancellationToken.None);

        if (_isDisposed || _year != year || !string.Equals(_form, form, StringComparison.Ordinal))
        {
            return;
        }

        _isBusy = false;

        if (result.IsError)
        {
            _notice = ErrorText(result.FirstError);

            // A cancelled code prompt or a permission refusal changed nothing.
            if (result.FirstError.IsRecentCodeRequired || IsPermissionRefusal(result.FirstError))
            {
                return;
            }
        }
        else
        {
            onDone(result.Value);
        }

        await (IsNec ? LoadReviewAsync() : Task.WhenAll(LoadReviewAsync(), LoadReadinessAsync()));
    }

    private static bool IsPermissionRefusal(Error error)
        => error.Metadata?.ContainsKey(ApiExecutor.PermissionRefusalKey) == true;

    private static string ErrorText(Error error)
        => error.Type switch
        {
            _ when error.IsRecentCodeRequired || error.IsTooManyRequests => error.Description,
            ErrorType.Conflict or ErrorType.Validation => error.Description,
            ErrorType.NotFound => "That return is no longer there.",
            _ when IsPermissionRefusal(error) => "You do not have permission to do this.",
            _ => "It may or may not have gone through. Check the list before you try again.",
        };

    private void ClearKey()
    {
        Stop(ref _reviewWork);
        Stop(ref _readinessWork);
        Stop(ref _poll);
        _year = null;
        _review = null;
        _loadFailed = false;
        _latest.Clear();
        _drafts = [];
        _sent = [];
        _chosenStage = null;
        _reasons.Clear();
        _reasonErrors.Clear();
        _watching = null;
        _summary = null;
        _notice = null;
        _confirm = null;
        _isFileConfirmOpen = false;
        _isBusy = false;
        _readiness = null;
        _readinessState = EarningsLoadState.Loading;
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
        Stop(ref _readinessWork);
        Stop(ref _reviewWork);
        Stop(ref _poll);
    }
}