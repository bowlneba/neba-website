using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Contracts.Memberships.ListMembershipYears;
using Neba.Api.Contracts.Memberships.ListNonRenewals;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.Bowlers.Membership;

/// <summary>Every member of the year before who has not renewed, most tournaments first.</summary>
public sealed partial class NotRenewedList : ComponentBase, IDisposable
{
    private const string ApiName = "Memberships";
    private const int PageSize = 25;

    private CancellationTokenSource? _work;
    private bool _isDisposed;

    private int? _year;
    private int? _unknownYear;
    private (int Year, int Page)? _loadedFor;
    private IReadOnlyCollection<MembershipYearResponse>? _years;
    private PaginationResponse<NonRenewalResponse>? _list;
    private MembershipLoadState _state = MembershipLoadState.Loading;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IMembershipsApi MembershipsApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    /// <summary>The membership year in the address; none means the current one.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    /// <summary>The page in the address; none means the first.</summary>
    [SupplyParameterFromQuery(Name = "page")]
    public int? Page { get; set; }

    private string Heading
        => _year is { } year ? "Not renewed yet, " + MembershipDisplay.Year(year) : "Not renewed yet";

    private string? Subheading
        => _year is { } year
            ? "Members in " + MembershipDisplay.Year(year - 1) + " who bowled 3 or more tournaments"
            : null;

    private MembershipYearResponse? PriorYear => _years?.FirstOrDefault(entry => entry.Year == _year - 1);

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
        // On the way to another portal page, this one still hears the new address.
        => IsAtThisPage() ? LoadForAddressAsync() : Task.CompletedTask;

    private bool IsAtThisPage()
        => string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, MembershipModule.NotRenewedRoute, StringComparison.OrdinalIgnoreCase);

    private bool IsStill(string address)
        => !_isDisposed && string.Equals(Navigation.Uri, address, StringComparison.Ordinal);

    private string PageHref(int page) => MembershipModule.NotRenewedHref(_year!.Value, page);

    private async Task LoadForAddressAsync()
    {
        var failed = _state == MembershipLoadState.Failed;

        if (_years is null && !await LoadYearsAsync())
        {
            return;
        }

        var year = Year ?? _years!.FirstOrDefault(entry => entry.IsCurrent)?.Year;
        _unknownYear = year is { } asked && _years!.All(entry => entry.Year != asked) ? asked : null;

        if (year is not { } chosen || _unknownYear is not null)
        {
            Cancel(ref _work);
            _year = null;
            _list = null;
            _loadedFor = null;
            _state = MembershipLoadState.Loaded;
            ShowChanges();
            return;
        }

        var page = Math.Max(Page ?? 1, 1);

        if (_loadedFor != (chosen, page) || failed)
        {
            await LoadListAsync(chosen, page);
        }
    }

    // False when the years did not load, or the person has since moved on.
    private async Task<bool> LoadYearsAsync()
    {
        var address = Navigation.Uri;
        var token = Restart(ref _work);
        _state = MembershipLoadState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "ListMembershipYears", MembershipsApi.ListMembershipYearsAsync, token);

        if (token.IsCancellationRequested)
        {
            return false;
        }

        if (result.IsError)
        {
            _state = MembershipLoadState.Failed;
            ShowChanges();
            return false;
        }

        _years = [.. result.Value.Items];

        return IsStill(address);
    }

    private async Task LoadListAsync(int year, int page)
    {
        var token = Restart(ref _work);

        // The rows stay while the person pages through one year.
        if (_year != year)
        {
            _list = null;
        }

        _year = year;
        _loadedFor = (year, page);
        _state = MembershipLoadState.Loading;
        ShowChanges();

        var result = await Executor.ExecuteAsync(
            ApiName, "ListNonRenewals",
            ct => MembershipsApi.ListNonRenewalsAsync(year, page, PageSize, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _list = null;
            _state = MembershipLoadState.Failed;
            ShowChanges();
            return;
        }

        var lastPage = Math.Max(result.Value.TotalPages, 1);

        if (page > lastPage)
        {
            // The only navigation the page starts on its own; never after the person has left.
            if (IsAtThisPage())
            {
                _list = null;
                Navigation.NavigateTo(MembershipModule.NotRenewedHref(year, lastPage), replace: true);
            }

            return;
        }

        _list = result.Value;
        _state = MembershipLoadState.Loaded;
        ShowChanges();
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
        Cancel(ref _work);
    }
}
