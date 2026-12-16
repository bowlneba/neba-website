using System.Diagnostics.CodeAnalysis;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Filing;

/// <summary>Tax Reporting &gt; 1099 Filing: review a year's 1099-MISC returns.</summary>
public sealed partial class TaxFilingPage : ComponentBase, IDisposable
{
    private const string ApiName = "TaxReporting";
    private const string Form = TaxFormValues.Misc1099;
    private const string ReadinessPanelId = "filing-readiness";

    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _readinessWork;
    private CancellationTokenSource? _reviewWork;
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

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ITaxReportingApi TaxReportingApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The tax year; absent means the page's default.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    private string? HeaderText
        => _outOfRangeYear is null && _year is { } year ? "1099-MISC for tax year " + TaxEarningsDisplay.YearText(year) : null;

    private DateOnly Today => TaxFilingDisplay.EasternDate(TimeProvider.GetUtcNow());

    private bool IsRunning
        => _review?.LatestFiling?.State is TaxFilingStateValues.Queued or TaxFilingStateValues.Running;

    private int PreparedCount => _drafts.Count(row => row.Status == TaxReturnStatusValues.Prepared);

    private int OutOfDateCount => _drafts.Count(row => row.IsOutOfDate);

    private int FailedReadyCount
        => _review?.Candidates.Concat(_review.Blocked).Count(row => _latest.TryGetValue(row.BowlerId, out var latest)
            && TaxFilingDisplay.IsFailed(latest.Status)) ?? 0;

    private bool IsNobody
        => _review is { Candidates.Count: 0, Blocked.Count: 0, LeftOut.Count: 0, Returns.Count: 0 } && !IsRunning;

    // An unknown result stops being news once no return is waiting on it.
    private string? FailureText
        => _review?.LatestFiling is { State: TaxFilingStateValues.Failed } filing
            && (filing.FailureCode != TaxFilingFailureValues.ResultUnknown
                || _review.Returns.Any(row => row.Status is TaxReturnStatusValues.Filing or TaxReturnStatusValues.Preparing))
            ? TaxFilingDisplay.FailureText(filing.FailureCode, filing.Kind)
            : null;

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

        List<Task> work = [LoadReviewAsync(), LoadReadinessAsync()];

        if (_years is null)
        {
            work.Add(LoadYearsAsync());
        }

        return Task.WhenAll(work);
    }

    private void ChangeYear(int year) => Navigation.NavigateTo(TaxFilingModule.Href(year));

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
        if (_year is not { } year)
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

        var result = await Executor.ExecuteAsync(
            ApiName, "GetFilingReview", ct => TaxReportingApi.GetFilingReviewAsync(year, Form, ct), token);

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

        _chosenStage ??= DefaultStage(review);
    }

    private FilingStage DefaultStage(FilingReviewResponse review)
    {
        if (PreparedCount > 0)
        {
            return FilingStage.CheckAndFile;
        }

        return _sent.Count > 0 && !IsRunning && review.Candidates.Count == 0 ? FilingStage.FollowUp : FilingStage.Prepare;
    }

    private void ClearYear()
    {
        Stop(ref _reviewWork);
        Stop(ref _readinessWork);
        _year = null;
        _review = null;
        _loadFailed = false;
        _latest.Clear();
        _drafts = [];
        _sent = [];
        _chosenStage = null;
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
    }
}
