using System.Diagnostics.CodeAnalysis;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Contracts.Memberships.GetFirstSeasonCounts;
using Neba.Api.Contracts.Memberships.GetMemberCounts;
using Neba.Api.Contracts.Memberships.ListMembershipYears;
using Neba.Api.Contracts.Memberships.ListNonRenewals;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.Bowlers.Membership;

/// <summary>Bowlers &gt; Membership: a year's members against the year before, who has not renewed and who is new.</summary>
public sealed partial class MembershipDashboard : ComponentBase, IDisposable
{
    private const string ApiName = "Memberships";
    private const int TopNotRenewed = 5;

    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _countsWork;
    private CancellationTokenSource? _lapsedWork;
    private CancellationTokenSource? _firstWork;
    private bool _isDisposed;

    private int? _year;
    private int? _unknownYear;
    private IReadOnlyCollection<string> _excluded = [];
    private (int Year, string Excluded)? _countsLoadedFor;
    private int? _panelsLoadedFor;

    private IReadOnlyCollection<MembershipYearResponse>? _years;
    private MembershipLoadState _yearsState = MembershipLoadState.Loading;
    private MemberCountsResponse? _counts;
    private MembershipLoadState _countsState = MembershipLoadState.Loading;
    private PaginationResponse<NonRenewalResponse>? _lapsed;
    private MembershipLoadState _lapsedState = MembershipLoadState.Loading;
    private FirstSeasonCountsResponse? _first;
    private MembershipLoadState _firstState = MembershipLoadState.Loading;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IMembershipsApi MembershipsApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    /// <summary>The membership year in the address; none means the current one.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    /// <summary>The codes of the types turned off.</summary>
    [SupplyParameterFromQuery(Name = "excludeType")]
    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "Blazor binds a repeated query parameter only to an array.")]
    public string[]? ExcludeType { get; set; }

    private bool AllTypesOff => _excluded.Count == MembershipDisplay.YearlyTypes.Count;

    private MembershipYearResponse? PriorYear => _years?.FirstOrDefault(entry => entry.Year == _year - 1);

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
        // On the way to another portal page, this one still hears the new address.
        => IsAtThisPage() ? LoadForAddressAsync() : Task.CompletedTask;

    private bool IsAtThisPage()
        => string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, MembershipModule.Route, StringComparison.OrdinalIgnoreCase);

    private bool IsStill(string address)
        => !_isDisposed && string.Equals(Navigation.Uri, address, StringComparison.Ordinal);

    private async Task LoadForAddressAsync()
    {
        // Anything that is not a yearly type's code is dropped.
        _excluded = [.. MembershipDisplay.YearlyTypes
            .Select(type => type.Value)
            .Where(code => ExcludeType?.Contains(code, StringComparer.Ordinal) == true)];

        if (_years is null)
        {
            var address = Navigation.Uri;
            await LoadYearsAsync();

            if (_years is null || !IsStill(address))
            {
                return;
            }
        }

        var year = Year ?? _years.FirstOrDefault(entry => entry.IsCurrent)?.Year;
        _unknownYear = year is { } asked && _years.All(entry => entry.Year != asked) ? asked : null;

        if (year is null || _unknownYear is not null)
        {
            CancelPanels();
            _year = null;
            _countsLoadedFor = null;
            _panelsLoadedFor = null;
            ShowChanges();
            return;
        }

        _year = year;
        List<Task> work = [];
        var countsKey = (year.Value, string.Join(',', _excluded));

        if (_countsLoadedFor != countsKey)
        {
            _countsLoadedFor = countsKey;
            work.Add(LoadCountsAsync());
        }

        // The type checkboxes do not change these two.
        if (_panelsLoadedFor != year)
        {
            _panelsLoadedFor = year;
            work.Add(LoadLapsedAsync());
            work.Add(LoadFirstSeasonAsync());
        }

        await Task.WhenAll(work);
    }

    private void ChangeYear(int year) => Navigation.NavigateTo(MembershipModule.Href(year, _excluded));

    private void ChangeTypes(IReadOnlyCollection<string> excluded)
        => Navigation.NavigateTo(MembershipModule.Href(_year, excluded));

    private async Task LoadYearsAsync()
    {
        var token = Restart(ref _yearsWork);
        _yearsState = MembershipLoadState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "ListMembershipYears", MembershipsApi.ListMembershipYearsAsync, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _years = result.IsError ? null : [.. result.Value.Items];
        _yearsState = result.IsError ? MembershipLoadState.Failed : MembershipLoadState.Loaded;
        ShowChanges();
    }

    private async Task LoadCountsAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _countsWork);
        var excluded = _excluded;
        _counts = null;
        _countsState = MembershipLoadState.Loading;
        ShowChanges();

        var result = await Executor.ExecuteAsync(
            ApiName, "GetMemberCounts", ct => MembershipsApi.GetMemberCountsAsync(year, excluded, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _counts = result.IsError ? null : result.Value;
        _countsState = result.IsError ? MembershipLoadState.Failed : MembershipLoadState.Loaded;
        ShowChanges();
    }

    private async Task LoadLapsedAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _lapsedWork);
        _lapsed = null;
        _lapsedState = MembershipLoadState.Loading;
        ShowChanges();

        var result = await Executor.ExecuteAsync(
            ApiName, "ListNonRenewals",
            ct => MembershipsApi.ListNonRenewalsAsync(year, 1, TopNotRenewed, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _lapsed = result.IsError ? null : result.Value;
        _lapsedState = result.IsError ? MembershipLoadState.Failed : MembershipLoadState.Loaded;
        ShowChanges();
    }

    private async Task LoadFirstSeasonAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _firstWork);
        _first = null;
        _firstState = MembershipLoadState.Loading;
        ShowChanges();

        var result = await Executor.ExecuteAsync(
            ApiName, "GetFirstSeasonCounts", ct => MembershipsApi.GetFirstSeasonCountsAsync(year, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _first = result.IsError ? null : result.Value;
        _firstState = result.IsError ? MembershipLoadState.Failed : MembershipLoadState.Loaded;
        ShowChanges();
    }

    private void CancelPanels()
    {
        Cancel(ref _countsWork);
        Cancel(ref _lapsedWork);
        Cancel(ref _firstWork);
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
        CancelPanels();
    }
}
