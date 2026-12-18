using System.Diagnostics.CodeAnalysis;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Contracts.TaxReporting.ListTaxYears;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Pay;

/// <summary>Tax Reporting &gt; Pay: what NEBA paid each person for work in a year, and the year's entry count.</summary>
public sealed partial class TaxPayPage : ComponentBase, IDisposable
{
    private const string ApiName = "TaxReporting";

    // Each load owns its token: a newer load cancels the older, and a cancelled answer is dropped.
    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _payWork;
    private CancellationTokenSource? _countWork;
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

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ITaxReportingApi TaxReportingApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The tax year; absent means the Filing page's default (January to April opens on the year just ended).</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    private string? HeaderText
        => _outOfRangeYear is null && _year is { } year ? TaxPayDisplay.HeaderText(year, _pay) : null;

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
        ShowChanges();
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

    private void SetRate(string text) => _rate = text;

    private void ClearYear()
    {
        Stop(ref _payWork);
        Stop(ref _countWork);
        _year = null;
        _pay = null;
        _payState = EarningsLoadState.Loading;
        _count = null;
        _countState = EarningsLoadState.Loading;
        _rate = string.Empty;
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
    }
}
