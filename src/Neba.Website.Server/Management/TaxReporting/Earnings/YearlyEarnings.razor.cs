using ErrorOr;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

/// <summary>Tax Reporting &gt; 1099 Earnings: a year's earners, whether the year is ready to file, and each bowler's sources.</summary>
public sealed partial class YearlyEarnings : ComponentBase, IDisposable
{
    private const int PageSize = 25;
    private const string ApiName = "TaxReporting";
    private const string ReadinessPanelId = "tax-readiness";

    // Each load owns its token: a newer load cancels the older, and a cancelled answer is dropped.
    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _summaryWork;
    private CancellationTokenSource? _listWork;
    private CancellationTokenSource? _readinessWork;
    private readonly Dictionary<string, CancellationTokenSource> _sourcesWork = [with(StringComparer.Ordinal)];
    private bool _isDisposed;

    private int? _year;
    private int? _outOfRangeYear;
    private bool _noCurrentYear;
    private string _filter = YearlyEarningsFilterValues.All;
    private int _pageNumber = 1;
    private int? _detailsLoadedFor;
    private (int Year, string Filter, int Page)? _listLoadedFor;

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

    /// <summary>The tax year; absent means the current one, as the API decides.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    /// <summary>Which earners are listed.</summary>
    [SupplyParameterFromQuery(Name = "filter")]
    public string? Filter { get; set; }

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

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
        // On the way to another portal page, this one still hears the new address, with no parameters in it.
        => IsAtThisPage() ? LoadForAddressAsync() : Task.CompletedTask;

    private async Task LoadForAddressAsync()
    {
        _filter = Filter is not null && TaxEarningsDisplay.Filters.Contains(Filter, StringComparer.Ordinal)
            ? Filter
            : YearlyEarningsFilterValues.All;
        _pageNumber = Page is > 0 ? Page.Value : 1;
        _noCurrentYear = false;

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

        var listKey = (year.Value, _filter, _pageNumber);

        if (_listLoadedFor != listKey)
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
        }

        if (_listLoadedFor != listKey)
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

    private string PageHref(int page) => TaxEarningsModule.Href(_year, _filter, page);

    private void ChangeYear(int year) => Navigation.NavigateTo(TaxEarningsModule.Href(year, _filter));

    private void ChangeFilter(string filter) => Navigation.NavigateTo(TaxEarningsModule.Href(_year, filter));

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

        if (_listLoadedFor is not { } prior || prior.Filter != filter)
        {
            _list = null;
        }

        _listLoadedFor = (year, filter, page);
        _listLoading = true;
        _listFailed = false;

        var result = await Executor.ExecuteAsync(
            ApiName, "ListYearlyEarnings",
            ct => TaxReportingApi.ListYearlyEarningsAsync(year, filter, page, PageSize, cancellationToken: ct), token);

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

        var lastPage = Math.Max(result.Value.TotalPages, 1);

        if (page > lastPage)
        {
            // The only navigation the page starts on its own; never after the person has left.
            if (!IsAtThisPage())
            {
                return;
            }

            _list = null;
            Navigation.NavigateTo(TaxEarningsModule.Href(year, filter, lastPage), replace: true);
            return;
        }

        _list = result.Value;
        ShowChanges();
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

    private void ClearYear()
    {
        Cancel(ref _summaryWork);
        Cancel(ref _readinessWork);
        Cancel(ref _listWork);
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
        CloseAllSources();
    }
}