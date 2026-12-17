using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Humanizer;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.ListTinDifferences;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Api.Contracts.TaxReporting.SetScholarships;
using Neba.Website.Server.Management.TaxReporting.TinMatching;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

/// <summary>Tax Reporting &gt; Earnings: a year's earners, whether the year is ready to file, and each bowler's sources.</summary>
public sealed partial class YearlyEarnings : ComponentBase, IDisposable
{
    private const int PageSize = 25;
    private const string ApiName = "TaxReporting";
    private const string ReadinessPanelId = "tax-readiness";
    private static readonly TimeSpan PollEvery = TimeSpan.FromSeconds(60);

    // The bulk job is quick; after this many reads the bar shows the count and the button again.
    private const int QueuedTickLimit = 5;

    // Each load owns its token: a newer load cancels the older, and a cancelled answer is dropped.
    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _summaryWork;
    private CancellationTokenSource? _listWork;
    private CancellationTokenSource? _readinessWork;
    private CancellationTokenSource? _poll;
    private CancellationTokenSource? _countsWork;
    private CancellationTokenSource? _differsCountWork;
    private CancellationTokenSource? _differencesWork;
    private readonly Dictionary<string, CancellationTokenSource> _sourcesWork = [with(StringComparer.Ordinal)];
    private bool _isDisposed;

    private int? _year;
    private int? _outOfRangeYear;
    private bool _noCurrentYear;
    private string _filter = YearlyEarningsFilterValues.All;
    private int _pageNumber = 1;
    private int? _detailsLoadedFor;
    private (int Year, string Filter, string? TinStatus, int Page)? _listLoadedFor;
    private string? _tinStatus;
    private bool _isDiffersView;
    private bool _canVerify;
    private bool _canFile;
    private bool _isSavingScholarship;

    // Unsaved ticks by bowler id, then tournament id; they last until saved, undone or the address changes.
    private readonly Dictionary<string, Dictionary<string, bool>> _marks = [with(StringComparer.Ordinal)];
    private string? _marksAddress;
    private YearlyEarningsCountsResponse? _counts;
    private bool _countsFailed;
    private int? _differsCount;
    private IReadOnlyCollection<TinDifferenceResponse>? _differences;
    private bool _differencesFailed;
    private int? _confirmingYear;
    private bool _isCheckingAll;
    private bool _queued;
    private int _queuedTicks;
    private string? _checkAllError;

    private IReadOnlyCollection<TaxYearResponse>? _years;
    private EarningsLoadState _yearsState = EarningsLoadState.Loading;

    private TaxYearDetailResponse? _summary;
    private EarningsLoadState _summaryState = EarningsLoadState.Loading;

    private PaginationResponse<YearlyEarningsListItemResponse>? _list;
    private bool _listLoading = true;
    private bool _listFailed;

    private TaxYearReadinessResponse? _readiness;
    private EarningsLoadState _readinessState = EarningsLoadState.Loading;
    private bool _readinessOpen;

    private readonly Dictionary<string, OpenBowlerSources> _open = [with(StringComparer.Ordinal)];

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ITaxReportingApi TaxReportingApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The tax year; absent means the current one, as the API decides.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    /// <summary>Which earners are listed.</summary>
    [SupplyParameterFromQuery(Name = "filter")]
    public string? Filter { get; set; }

    /// <summary>Which TIN status is listed; absent means any.</summary>
    [SupplyParameterFromQuery(Name = "tinStatus")]
    public string? TinStatus { get; set; }

    /// <summary>The page of that list.</summary>
    [SupplyParameterFromQuery(Name = "page")]
    public int? Page { get; set; }

    private string? HeaderText
        => _outOfRangeYear is null && _year is { } year ? TaxEarningsDisplay.HeaderText(year, _summary, _summaryState) : null;

    private TaxYearResponse? SelectedYear => _years?.FirstOrDefault(entry => entry.Year == _year);

    // The summary is the newer source; the years list gives the threshold while the summary loads.
    private decimal? ThresholdAmount => _summary is not null ? _summary.ThresholdAmount : SelectedYear?.ThresholdAmount;

    private bool HasNoThreshold => (_summary is not null || SelectedYear is not null) && ThresholdAmount is null;

    private bool YearsNeeded => _yearsWork is null || _yearsState == EarningsLoadState.Failed;

    private string View => _isDiffersView ? TaxEarningsModule.DiffersView : _filter;

    private string CheckAllMessage
        => _confirmingYear is { } year && ThresholdAmount is { } threshold
            ? "Only bowlers at or over the " + TaxEarningsDisplay.YearText(year) + " threshold of "
                + TaxEarningsDisplay.Money(threshold) + " are sent. "
                + "bowler".ToQuantity(_counts?.TinCheckableCount ?? 0, "N0", DisplayCulture.English)
                + " will be sent to TaxBandits. Bowlers already waiting for a result, verified, or out of tries are skipped."
            : string.Empty;

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks",
        Justification = "Blazor supplies this task for the component to await.")]
    protected override async Task OnInitializedAsync()
    {
        var state = await AuthenticationState;
        _canVerify = (await Authorization.AuthorizeAsync(state.User, Permissions.VerifyTin.PolicyName)).Succeeded;
        _canFile = (await Authorization.AuthorizeAsync(state.User, Permissions.FileTaxReturns.PolicyName)).Succeeded;
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
        // On the way to another portal page, this one still hears the new address, with no parameters in it.
        => IsAtThisPage() ? LoadForAddressAsync() : Task.CompletedTask;

    private void ReadAddress()
    {
        // An address change that reached here was let through by the guard, so its ticks are given up.
        if (!string.Equals(_marksAddress, Navigation.Uri, StringComparison.Ordinal))
        {
            _marksAddress = Navigation.Uri;
            _marks.Clear();
        }

        _isDiffersView = string.Equals(Filter, TaxEarningsModule.DiffersView, StringComparison.Ordinal);
        _filter = Filter is not null && TaxEarningsDisplay.Filters.Contains(Filter, StringComparer.Ordinal)
            ? Filter
            : YearlyEarningsFilterValues.All;
        _tinStatus = TinStatus is not null && TinStatusValues.All.Contains(TinStatus, StringComparer.Ordinal) ? TinStatus : null;
        _pageNumber = Page is > 0 ? Page.Value : 1;
        _noCurrentYear = false;
    }

    private async Task LoadForAddressAsync()
    {
        ReadAddress();

        if (Year is { } requested && !TaxEarningsDisplay.IsTaxYear(requested))
        {
            ClearYear();
            _outOfRangeYear = requested;
            return;
        }

        _outOfRangeYear = null;
        var year = Year ?? CurrentYear() ?? await LoadCurrentYearAsync();

        if (year is null)
        {
            return;
        }

        if (year != _year)
        {
            ClearYear();
            _year = year;
        }

        var listKey = (year.Value, _filter, _tinStatus, _pageNumber);

        if (_isDiffersView || _listLoadedFor != listKey)
        {
            CloseAllSources();
        }

        List<Task> work = [];

        if (YearsNeeded)
        {
            work.Add(LoadYearsAsync());
        }

        if (_detailsLoadedFor != year)
        {
            _detailsLoadedFor = year;
            work.Add(LoadSummaryAsync());
            work.Add(LoadReadinessAsync());
            work.Add(LoadCountsAsync());
            work.Add(LoadDiffersCountAsync());
        }

        if (_isDiffersView)
        {
            _listLoadedFor = null;
            work.Add(LoadDifferencesAsync());
        }
        else if (_listLoadedFor != listKey)
        {
            work.Add(LoadListAsync());
        }

        // Each load renders when it answers, so a slow readiness never holds up the list.
        await Task.WhenAll(work);
    }

    // Null when there is no current year, the years did not load, or the address has moved on.
    private async Task<int?> LoadCurrentYearAsync()
    {
        ClearYear();
        var address = Navigation.Uri;
        await LoadYearsAsync();

        // A newer address has its own call to LoadForAddressAsync.
        if (!IsStill(address))
        {
            return null;
        }

        var year = CurrentYear();
        _noCurrentYear = year is null && _yearsState == EarningsLoadState.Loaded;
        return year;
    }

    private bool IsAtThisPage()
        => string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, TaxEarningsModule.Route, StringComparison.OrdinalIgnoreCase);

    private bool IsStill(string address)
        => !_isDisposed && string.Equals(Navigation.Uri, address, StringComparison.Ordinal);

    private int? CurrentYear() => _years?.FirstOrDefault(entry => entry.IsCurrent)?.Year;

    private bool ShowsPending
        => _isDiffersView
            ? _differences?.Any(row => row.Status == TinStatusValues.Pending) == true
            : _list?.Items.Any(row => row.TinStatus == TinStatusValues.Pending) == true;

    private string PageHref(int page) => TaxEarningsModule.Href(_year, _filter, page, _tinStatus);

    private void ChangeYear(int year) => Navigation.NavigateTo(TaxEarningsModule.Href(year, View, tinStatus: _tinStatus));

    private void ChangeFilter(string filter)
        => Navigation.NavigateTo(TaxEarningsModule.Href(_year, filter, tinStatus: _tinStatus));

    private void ChangeTinStatus(string tinStatus)
        => Navigation.NavigateTo(TaxEarningsModule.Href(_year, _filter, tinStatus: tinStatus.Length == 0 ? null : tinStatus));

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

    private async Task LoadSummaryAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _summaryWork);
        _summary = null;
        _summaryState = EarningsLoadState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxYear", ct => TaxReportingApi.GetTaxYearAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _summary = result.IsError ? null : result.Value;
        _summaryState = result.IsError ? EarningsLoadState.Failed : EarningsLoadState.Loaded;
        ShowChanges();
    }

    private async Task LoadReadinessAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _readinessWork);
        _readiness = null;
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

    private async Task LoadListAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _listWork);
        var filter = _filter;
        var page = _pageNumber;
        var tinStatus = _tinStatus;

        if (_listLoadedFor is not { } prior || prior.Filter != filter || prior.TinStatus != tinStatus)
        {
            _list = null;
        }

        _listLoadedFor = (year, filter, tinStatus, page);
        _listLoading = true;
        _listFailed = false;

        var result = await Executor.ExecuteAsync(
            ApiName, "ListYearlyEarnings",
            ct => TaxReportingApi.ListYearlyEarningsAsync(year, filter, page, PageSize, tinStatus, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _listLoading = false;

        if (result.IsError)
        {
            _listFailed = true;
            _list = null;
            ShowChanges();
            return;
        }

        if (GoToLastPageIfPast(result.Value.TotalPages, page, year, filter, tinStatus))
        {
            return;
        }

        _list = result.Value;
        UpdatePolling();
        ShowChanges();
    }

    // True when the page shown is past the last one, so the list must not be shown as empty.
    private bool GoToLastPageIfPast(int totalPages, int page, int year, string filter, string? tinStatus)
    {
        var lastPage = Math.Max(totalPages, 1);

        if (page <= lastPage)
        {
            return false;
        }

        // The only navigation the page starts on its own; never after the person has left.
        if (IsAtThisPage())
        {
            _list = null;
            Navigation.NavigateTo(TaxEarningsModule.Href(year, filter, lastPage, tinStatus), replace: true);
        }

        return true;
    }

    private async Task LoadCountsAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _countsWork);
        _countsFailed = false;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetYearlyEarningsCounts", ct => TaxReportingApi.GetYearlyEarningsCountsAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _counts = result.IsError ? null : result.Value;
        _countsFailed = result.IsError;
        ShowChanges();
    }

    private async Task LoadDiffersCountAsync()
    {
        var token = Restart(ref _differsCountWork);

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxProfileCounts", TaxReportingApi.GetTaxProfileCountsAsync, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        // The tab drops its number when the count does not load.
        _differsCount = result.IsError ? null : result.Value.DiffersFromSoftwareCount;
        ShowChanges();
    }

    private async Task LoadDifferencesAsync()
    {
        var token = Restart(ref _differencesWork);
        _differences = null;
        _differencesFailed = false;

        var result = await Executor.ExecuteAsync(
            ApiName, "ListTinDifferences", TaxReportingApi.ListTinDifferencesAsync, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _differences = result.IsError ? null : [.. result.Value.Items];
        _differencesFailed = result.IsError;
        UpdatePolling();
        ShowChanges();
    }

    // The count is read again so the confirmation states what would be sent now.
    private async Task AskCheckAllAsync()
    {
        if (_year is not { } year || _isCheckingAll || _queued)
        {
            return;
        }

        _isCheckingAll = true;
        _checkAllError = null;
        await LoadCountsAsync();
        _isCheckingAll = false;

        if (_year == year && _counts is { TinCheckableCount: > 0 })
        {
            _confirmingYear = year;
        }
    }

    private async Task ConfirmCheckAllAsync()
    {
        if (_confirmingYear is not { } year || _isCheckingAll)
        {
            return;
        }

        _isCheckingAll = true;

        var result = await Executor.ExecuteAsync(
            ApiName, "CheckAllUnverifiedTins",
            ct => TaxReportingApi.CheckAllUnverifiedTinsAsync(year, ct), CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        _isCheckingAll = false;
        _confirmingYear = null;

        if (result.IsError)
        {
            _checkAllError = TinMatchingDisplay.ErrorText(result.FirstError);
            return;
        }

        _queued = result.Value.QueuedCount > 0;
        _queuedTicks = 0;
        Toasts.Show("Checks queued",
            "bowler".ToQuantity(result.Value.QueuedCount, "N0", DisplayCulture.English) + " queued for checking.",
            NotifySeverity.Success);
        UpdatePolling();
    }

    // Re-reads each minute while a shown bowler waits for TaxBandits, or queued checks have not started.
    private void UpdatePolling()
    {
        if (_isDisposed || !(_queued || ShowsPending))
        {
            Cancel(ref _poll);
            return;
        }

        if (_poll is null)
        {
            _poll = new CancellationTokenSource();
            _ = PollAsync(_poll.Token);
        }
    }

    private async Task PollAsync(CancellationToken token)
    {
        try
        {
            using var timer = new PeriodicTimer(PollEvery, TimeProvider);

            while (await timer.WaitForNextTickAsync(token))
            {
                await InvokeAsync(() => RefreshShownAsync(token));
            }
        }
        catch (OperationCanceledException)
        {
            // Nothing shown is waiting, or the page closed.
        }
    }

    // Replaces what is shown without a skeleton and leaves open rows open. A failure keeps what was there.
    private async Task RefreshShownAsync(CancellationToken token)
    {
        if (_isDiffersView)
        {
            await RefreshDifferencesAsync(token);
        }
        else if (_listLoadedFor is { } key && !_listLoading && await RefreshListAsync(key, token))
        {
            return;
        }

        if (_queued)
        {
            await LoadCountsAsync();

            // Some may stay unverified (a hand-off that failed), so the wait has a limit.
            if (_counts is { TinCheckableCount: 0 } || ++_queuedTicks >= QueuedTickLimit)
            {
                _queued = false;
            }
        }

        UpdatePolling();
        ShowChanges();
    }

    private async Task RefreshDifferencesAsync(CancellationToken token)
    {
        var differences = await Executor.ExecuteAsync(
            ApiName, "ListTinDifferences", TaxReportingApi.ListTinDifferencesAsync, token);

        if (!token.IsCancellationRequested && !differences.IsError)
        {
            _differences = [.. differences.Value.Items];
            _differsCount = _differences.Count;
        }
    }

    // True when the page shown no longer exists and another one is being opened.
    private async Task<bool> RefreshListAsync((int Year, string Filter, string? TinStatus, int Page) key, CancellationToken token)
    {
        var list = await Executor.ExecuteAsync(
            ApiName, "ListYearlyEarnings",
            ct => TaxReportingApi.ListYearlyEarningsAsync(key.Year, key.Filter, key.Page, PageSize, key.TinStatus, ct), token);

        if (token.IsCancellationRequested || list.IsError || _listLoadedFor != key)
        {
            return false;
        }

        // Results that came in can leave fewer pages than the one shown.
        if (GoToLastPageIfPast(list.Value.TotalPages, key.Page, key.Year, key.Filter, key.TinStatus))
        {
            return true;
        }

        _list = list.Value;
        return false;
    }

    private Task ToggleSourcesAsync(string bowlerId)
    {
        if (_open.Remove(bowlerId))
        {
            CancelSources(bowlerId);
            return Task.CompletedTask;
        }

        return LoadSourcesAsync(bowlerId);
    }

    // Loaded once per open; kept while the row stays open.
    private async Task LoadSourcesAsync(string bowlerId)
    {
        if (_year is not { } year)
        {
            return;
        }

        CancelSources(bowlerId);
        var work = new CancellationTokenSource();
        _sourcesWork[bowlerId] = work;
        var token = work.Token;
        _open[bowlerId] = OpenBowlerSources.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetBowlerYearlyEarnings",
            ct => TaxReportingApi.GetBowlerYearlyEarningsAsync(year, bowlerId, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _sourcesWork.Remove(bowlerId);
        work.Dispose();

        if (result.IsError)
        {
            var failure = result.FirstError.Type == ErrorType.NotFound ? EarningsLoadState.NotFound : EarningsLoadState.Failed;
            _open[bowlerId] = new OpenBowlerSources(failure);
        }
        else
        {
            _open[bowlerId] = new OpenBowlerSources(EarningsLoadState.Loaded, result.Value);
        }

        ShowChanges();
    }

    private void ChangeScholarship(ScholarshipChange change)
    {
        var saved = _open.TryGetValue(change.BowlerId, out var sources)
            && sources.Earnings?.TournamentEarnings.Any(tournament =>
                tournament.TournamentId == change.TournamentId && tournament.IsScholarship) == true;

        if (!_marks.TryGetValue(change.BowlerId, out var marks))
        {
            marks = [with(StringComparer.Ordinal)];
            _marks[change.BowlerId] = marks;
        }

        // A tick put back to what is saved is no longer a change.
        if (change.IsScholarship == saved)
        {
            marks.Remove(change.TournamentId);
        }
        else
        {
            marks[change.TournamentId] = change.IsScholarship;
        }

        if (marks.Count == 0)
        {
            _marks.Remove(change.BowlerId);
        }
    }

    private void DiscardScholarships(string bowlerId) => _marks.Remove(bowlerId);

    private async Task SaveScholarshipsAsync(string bowlerId)
    {
        if (_year is not { } year || _isSavingScholarship || !_marks.TryGetValue(bowlerId, out var marks))
        {
            return;
        }

        _isSavingScholarship = true;

        var request = new SetScholarshipsRequest
        {
            Year = year,
            BowlerId = bowlerId,
            Scholarships = new SetScholarshipsInput
            {
                Marks = [.. marks.Select(mark => new ScholarshipMarkInput { TournamentId = mark.Key, IsScholarship = mark.Value })]
            }
        };

        var result = await Executor.ExecuteAsync(
            ApiName, "SetScholarships",
            ct => TaxReportingApi.SetScholarshipsAsync(year, bowlerId, request, ct),
            CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        _isSavingScholarship = false;

        if (result.IsError)
        {
            Toasts.Show("Not saved", TinMatchingDisplay.ErrorText(result.FirstError), NotifySeverity.Error);
            return;
        }

        _marks.Remove(bowlerId);

        if (_year == year)
        {
            await ShowNewTotalsAsync(year, bowlerId);
        }
    }

    // Replaces the changed figures without a skeleton, so the open row stays where it is.
    private async Task ShowNewTotalsAsync(int year, string bowlerId)
    {
        var sources = await Executor.ExecuteAsync(
            ApiName, "GetBowlerYearlyEarnings",
            ct => TaxReportingApi.GetBowlerYearlyEarningsAsync(year, bowlerId, ct), CancellationToken.None);

        if (_isDisposed || _year != year)
        {
            return;
        }

        if (_open.ContainsKey(bowlerId))
        {
            _open[bowlerId] = sources.IsError
                ? new OpenBowlerSources(EarningsLoadState.Failed)
                : new OpenBowlerSources(EarningsLoadState.Loaded, sources.Value);
        }

        if (_listLoadedFor is { } key)
        {
            await RefreshListAsync(key, CancellationToken.None);
        }

        await Task.WhenAll(LoadSummaryAsync(), LoadCountsAsync());
        ShowChanges();
    }

    private void ClearYear()
    {
        Cancel(ref _summaryWork);
        Cancel(ref _readinessWork);
        Cancel(ref _listWork);
        Cancel(ref _poll);
        Cancel(ref _countsWork);
        Cancel(ref _differsCountWork);
        Cancel(ref _differencesWork);
        _counts = null;
        _countsFailed = false;
        _differsCount = null;
        _differences = null;
        _differencesFailed = false;
        _confirmingYear = null;
        _queued = false;
        _checkAllError = null;
        CloseAllSources();
        _year = null;
        _detailsLoadedFor = null;
        _listLoadedFor = null;
        _summary = null;
        _summaryState = EarningsLoadState.Loading;
        _readiness = null;
        _readinessState = EarningsLoadState.Loading;
        _list = null;
        _listLoading = true;
        _listFailed = false;
    }

    private void CloseAllSources()
    {
        foreach (var work in _sourcesWork.Values)
        {
            work.Cancel();
            work.Dispose();
        }

        _sourcesWork.Clear();
        _open.Clear();
    }

    private void CancelSources(string bowlerId)
    {
        if (_sourcesWork.Remove(bowlerId, out var work))
        {
            work.Cancel();
            work.Dispose();
        }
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
        Cancel(ref source);
        source = new CancellationTokenSource();
        return source.Token;
    }

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        Cancel(ref _yearsWork);
        Cancel(ref _summaryWork);
        Cancel(ref _listWork);
        Cancel(ref _readinessWork);
        Cancel(ref _poll);
        Cancel(ref _countsWork);
        Cancel(ref _differsCountWork);
        Cancel(ref _differencesWork);
        CloseAllSources();
    }
}