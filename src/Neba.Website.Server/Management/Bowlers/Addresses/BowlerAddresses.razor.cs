using ErrorOr;

using Humanizer;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.WebUtilities;

using Neba.Api.Contracts;
using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management.AddressChecking;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.ReferenceData;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Management.Bowlers.Addresses;

/// <summary>Bowlers &gt; Addresses: the list of bowlers and the one open beside it.</summary>
public sealed partial class BowlerAddresses : ComponentBase, IDisposable
{
    private const int PageSize = 25;
    private const string ApiName = "Bowlers";

    private static readonly string[] Filters =
    [
        BowlerAddressFilterValues.Unverified, BowlerAddressFilterValues.NoAddress,
        BowlerAddressFilterValues.CannotBeVerified, BowlerAddressFilterValues.NotSent,
        BowlerAddressFilterValues.Verified, BowlerAddressFilterValues.All,
    ];

    private enum PanelStatus { Empty, Loading, Loaded, NotFound, Failed }

    private enum PanelFocus { Unchanged, Heading }

    private CancellationTokenSource? _listWork;
    private CancellationTokenSource? _panelWork;
    private CancellationTokenSource? _lookupWork;
    private CancellationTokenSource? _countsWork;
    private CancellationTokenSource? _skipWork;
    private bool _isDisposed;

    private bool _canVerify;
    private string _filter = BowlerAddressFilterValues.Unverified;
    private int _pageNumber = 1;
    private string _search = string.Empty;
    private (string Filter, int Page)? _loaded;
    private PaginationResponse<BowlerAddressListItemResponse>? _list;
    private bool _listLoading = true;
    private bool _listFailed;
    private BowlerAddressCountsResponse? _counts;

    private IReadOnlyList<RegionOption>? _usStates;
    private IReadOnlyList<RegionOption>? _provinces;
    private bool _regionsFailed;

    private string? _openBowlerId;
    private string? _autoOpenedId;
    private bool _hasShownBowler;
    private BowlerAddressResponse? _bowler;
    private DateTimeOffset? _sendStatusLocal;
    private PanelStatus _panelStatus;
    private int _panelKey;
    // Counts the times the address changed who is open. The page's own reloads do not count.
    private int _visit;
    private bool _focusPanel;
    private AddressLookupState _lookup = AddressLookupState.NotRun;
    private AddressEditState _editState;
    private AddressNotice? _notice;
    private bool _isSaving;
    private bool _isResending;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IBowlersApi BowlersApi { get; set; } = default!;
    [Inject] private IAddressLookupsApi LookupsApi { get; set; } = default!;
    [Inject] private IReferenceDataService ReferenceData { get; set; } = default!;
    [Inject] private IClientTimeZoneService TimeZone { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider Authentication { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;

    /// <summary>Which list is shown.</summary>
    [SupplyParameterFromQuery(Name = "filter")]
    public string? Filter { get; set; }

    /// <summary>The page of that list.</summary>
    [SupplyParameterFromQuery(Name = "page")]
    public int? Page { get; set; }

    /// <summary>The open bowler.</summary>
    [SupplyParameterFromQuery(Name = "bowler")]
    public string? Bowler { get; set; }

    /// <summary>How long typing must pause before the list is searched.</summary>
    [Parameter]
    public int SearchDebounceMilliseconds { get; set; } = 300;

    private string? HeaderText
        => _counts is null
            ? null
            : "bowler address".ToQuantity(_counts.Unverified, "N0", DisplayCulture.English)
                + NotVerifiedVerb(_counts.Unverified);

    private static string NotVerifiedVerb(int count) => count == 1 ? " is not verified" : " are not verified";

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        var state = await Authentication.GetAuthenticationStateAsync();
        var result = await Authorization.AuthorizeAsync(state.User, Permissions.VerifyBowlerAddresses.PolicyName);
        _canVerify = result.Succeeded;
    }

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        // On the way to another portal page, this one still hears the new address, with no bowler in it.
        if (!IsAtThisPage())
        {
            return;
        }

        var filter = Filter is not null && Filters.Contains(Filter, StringComparer.Ordinal)
            ? Filter
            : BowlerAddressFilterValues.Unverified;
        var page = Page is > 0 ? Page.Value : 1;
        var listChanged = _loaded != (filter, page);
        _filter = filter;
        _pageNumber = page;

        var panel = Task.CompletedTask;

        if (!string.Equals(Bowler, _openBowlerId, StringComparison.Ordinal))
        {
            // The person has already left the open bowler, so nothing of theirs is left to guard.
            var isAutoOpen = Bowler is not null && Bowler == _autoOpenedId;
            _autoOpenedId = null;
            _visit++;
            ClosePanel();

            if (Bowler is not null)
            {
                panel = OpenBowlerAsync(Bowler, _hasShownBowler && !isAutoOpen ? PanelFocus.Heading : PanelFocus.Unchanged);
            }
        }

        var list = listChanged ? LoadListAsync() : Task.CompletedTask;

        await Task.WhenAll(panel, list);
        OpenFirstWhenNoneChosen();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await Task.WhenAll(LoadCountsAsync(), LoadRegionsAsync());
            StateHasChanged();
        }
    }

    private bool IsAtThisPage()
        => string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, BowlerAddressesModule.Route, StringComparison.OrdinalIgnoreCase);

    // False once the person has left the page or the bowler, even if they have since come back: the form is then a new
    // one, maybe with new typing. Take _visit before an await, and check it after, before acting on that bowler.
    private bool IsStillOpen(int visit)
        => !_isDisposed && IsAtThisPage() && _visit == visit;

    private string PageHref(int page) => BowlerAddressesModule.Href(_filter, page, _openBowlerId);

    private string RowHref(string bowlerId) => BowlerAddressesModule.Href(_filter, _pageNumber, bowlerId);

    private void ChangeFilter(string filter) => Navigation.NavigateTo(BowlerAddressesModule.Href(filter));

    // The guard asks this at the moment of a navigation. Its IsDirty parameter is only as new as the last render, and a
    // save or skip that then navigates has not rendered yet.
    private bool PassesGuard(Uri target)
        => _editState == AddressEditState.Clean || KeepsOpenBowler(target);

    private bool KeepsOpenBowler(Uri target)
        => _openBowlerId is not null
            && string.Equals(target.AbsolutePath, BowlerAddressesModule.Route, StringComparison.OrdinalIgnoreCase)
            && QueryHelpers.ParseQuery(target.Query).TryGetValue("bowler", out var bowler)
            && string.Equals(bowler.ToString(), _openBowlerId, StringComparison.Ordinal);

    private async Task SearchAsync(string term)
    {
        // The typing pause can end after the person has left for another page.
        if (!IsAtThisPage())
        {
            return;
        }

        _search = term.Trim();

        if (_pageNumber != 1)
        {
            Navigation.NavigateTo(BowlerAddressesModule.Href(_filter, 1, _openBowlerId), replace: true);
            return;
        }

        await LoadListAsync();
        OpenFirstWhenNoneChosen();
    }

    private async Task RetryListAsync()
    {
        await LoadListAsync();
        OpenFirstWhenNoneChosen();
    }

    private void OpenFirstWhenNoneChosen()
    {
        if (_isDisposed || !IsAtThisPage() || Bowler is not null || _listLoading || _list?.Items.FirstOrDefault() is not { } first)
        {
            return;
        }

        _autoOpenedId = first.BowlerId;
        Navigation.NavigateTo(RowHref(first.BowlerId), replace: true);
    }

    private Task<ErrorOr<PaginationResponse<BowlerAddressListItemResponse>>> FetchPageAsync(int page, CancellationToken token)
    {
        var filter = _filter;
        var search = _search.Length == 0 ? null : _search;

        return Executor.ExecuteAsync(
            ApiName, "ListBowlerAddresses",
            ct => BowlersApi.ListBowlerAddressesAsync(filter, search, page, PageSize, ct), token);
    }

    private async Task LoadListAsync()
    {
        var token = Restart(ref _listWork);

        if (_loaded is { } prior && prior.Filter != _filter)
        {
            _list = null;
        }

        _loaded = (_filter, _pageNumber);
        _listLoading = true;
        _listFailed = false;

        var result = await FetchPageAsync(_pageNumber, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _listLoading = false;

        if (result.IsError)
        {
            _listFailed = true;
            _list = null;
            return;
        }

        var lastPage = Math.Max(result.Value.TotalPages, 1);

        if (_pageNumber > lastPage)
        {
            if (!IsAtThisPage())
            {
                return;
            }

            _list = null;
            Navigation.NavigateTo(BowlerAddressesModule.Href(_filter, lastPage, Bowler), replace: true);
            return;
        }

        _list = result.Value;
    }

    private async Task LoadCountsAsync()
    {
        // Saves can overlap, so an older answer must not replace a newer one.
        var token = Restart(ref _countsWork);
        var result = await Executor.ExecuteAsync(ApiName, "GetBowlerAddressCounts", BowlersApi.GetBowlerAddressCountsAsync, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _counts = result.IsError ? null : result.Value;
    }

    private Task RefreshAsync() => Task.WhenAll(LoadListAsync(), LoadCountsAsync());

    private async Task LoadRegionsAsync()
    {
        _regionsFailed = false;
        var states = await ReferenceData.GetUsStatesAsync(CancellationToken.None);
        var provinces = await ReferenceData.GetCanadianProvincesAsync(CancellationToken.None);

        _usStates = states.IsError ? null : [.. states.Value.Select(state => new RegionOption(state.Code, state.Name))];
        _provinces = provinces.IsError
            ? null
            : [.. provinces.Value.Select(province => new RegionOption(province.Code, province.Name))];
        _regionsFailed = states.IsError || provinces.IsError;
    }

    private void ClosePanel()
    {
        Cancel(ref _panelWork);
        Cancel(ref _lookupWork);
        Cancel(ref _skipWork);
        _openBowlerId = null;
        _bowler = null;
        _panelStatus = PanelStatus.Empty;
        _lookup = AddressLookupState.NotRun;
        _editState = AddressEditState.Clean;
        _notice = null;
        _isSaving = false;
        _isResending = false;
    }

    private async Task OpenBowlerAsync(string bowlerId, PanelFocus focus)
    {
        ClosePanel();
        var token = Restart(ref _panelWork);
        _openBowlerId = bowlerId;
        _panelStatus = PanelStatus.Loading;
        _focusPanel = focus == PanelFocus.Heading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetBowlerAddress", ct => BowlersApi.GetBowlerAddressAsync(bowlerId, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            var isGone = result.FirstError.Type == ErrorType.NotFound;
            _panelStatus = isGone ? PanelStatus.NotFound : PanelStatus.Failed;

            if (isGone)
            {
                await LoadListAsync();
            }

            return;
        }

        var local = await TimeZone.ToLocalOrNullAsync(result.Value.SoftwareSendStatusAt);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _sendStatusLocal = local;
        _bowler = result.Value;
        _panelKey++;
        _panelStatus = PanelStatus.Loaded;
        _hasShownBowler = true;
    }

    private async Task ReloadAsync()
    {
        if (_openBowlerId is { } bowlerId)
        {
            await OpenBowlerAsync(bowlerId, PanelFocus.Heading);
        }
    }

    private async Task ReloadWithNoticeAsync(AddressNotice notice)
    {
        if (_openBowlerId is null)
        {
            return;
        }

        var visit = _visit;
        await ReloadAsync();

        if (IsStillOpen(visit))
        {
            _notice = notice;
        }
    }

    private async Task LookUpAsync(LookUpAddressRequest request)
    {
        var token = Restart(ref _lookupWork);
        _lookup = AddressLookupState.Running;
        _notice = null;

        var result = await Executor.ExecuteAsync(
            "AddressLookups", "LookUpAddress", ct => LookupsApi.LookUpAddressAsync(request, ct), token);

        if (!token.IsCancellationRequested)
        {
            _lookup = AddressLookupState.From(result);
        }
    }

    private void ClearLookup()
    {
        Cancel(ref _lookupWork);
        _lookup = AddressLookupState.NotRun;
    }

    private async Task SaveAsync(SaveBowlerAddressInput input)
    {
        if (_isSaving || _bowler is not { } bowler)
        {
            return;
        }

        _isSaving = true;
        _notice = null;
        var visit = _visit;
        var index = IndexOf(bowler.BowlerId);
        var listAtSave = _listWork;
        var request = new SaveBowlerAddressRequest { BowlerId = bowler.BowlerId, Address = input };

        // A save is not cancelled: leaving the bowler must not leave its outcome unknown.
        var result = await Executor.ExecuteAsync(
            ApiName, "SaveBowlerAddress", ct => BowlersApi.SaveBowlerAddressAsync(bowler.BowlerId, request, ct),
            CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        if (_visit != visit)
        {
            await ReportLeftBowlerAsync(
                bowler.BowlerId,
                result.IsError ? "Address not saved" : "Address saved",
                result.IsError ? bowler.BowlerName + "'s address may not have saved." : bowler.BowlerName + "'s address was saved.",
                result.IsError ? NotifySeverity.Error : NotifySeverity.Success);
            return;
        }

        if (result.IsError)
        {
            _isSaving = false;

            if (result.FirstError.Type == ErrorType.Validation && input.MatchToken is not null)
            {
                // The refused match cannot be sent again.
                ClearLookup();
            }

            await HandleSaveErrorAsync(result.FirstError);
            return;
        }

        // The form stays locked until the next load replaces it: it still holds the version just saved over.
        _editState = AddressEditState.Clean;
        Toasts.Show("Address saved", bowler.BowlerName + "'s address was saved.", NotifySeverity.Success);
        // Only the header and the filter need the counts, so the next bowler does not wait for them.
        var counts = LoadCountsAsync();

        if (IsStillOpen(visit))
        {
            await AdvanceAfterSaveAsync(bowler.BowlerId, visit, index, listAtSave);
        }

        await counts;
    }

    // The answer for a bowler the person has left: say how it went, and bring the list and counts up to date.
    private async Task ReportLeftBowlerAsync(string bowlerId, string title, string message, NotifySeverity severity)
    {
        Toasts.Show(title, message, severity);

        // Back on that bowler, the form may show what was there before the action. Typing is left alone.
        var reload = _openBowlerId == bowlerId && _editState == AddressEditState.Clean && IsAtThisPage()
            ? ReloadAsync()
            : Task.CompletedTask;
        var counts = LoadCountsAsync();
        await LoadListAsync();
        // This load may have replaced a new filter's, which would have opened its first row.
        OpenFirstWhenNoneChosen();
        await Task.WhenAll(counts, reload);
    }

    private async Task HandleSaveErrorAsync(Error error)
    {
        switch (error.Type)
        {
            case ErrorType.Conflict:
                await ReloadWithNoticeAsync(new("Someone else changed this bowler first.", "It has been reloaded. Look up again."));
                break;
            case ErrorType.NotFound:
                await ShowGoneAsync();
                break;
            case ErrorType.Validation:
                _notice = new(null, error.Description);
                break;
            default:
                _notice = new(null, "The save may or may not have gone through. Reload to check.", OfferReload: true);
                break;
        }
    }

    private Task ShowGoneAsync()
    {
        _bowler = null;
        _editState = AddressEditState.Clean;
        _panelStatus = PanelStatus.NotFound;
        return RefreshAsync();
    }

    private async Task AdvanceAfterSaveAsync(string savedId, int visit, int index, CancellationTokenSource? listAtSave)
    {
        // A list the person has since changed no longer says who comes next.
        if (index < 0 || !ReferenceEquals(listAtSave, _listWork))
        {
            await StayOnSavedAsync(visit, reloadList: index < 0);
            return;
        }

        var token = Restart(ref _listWork);
        var page = _pageNumber;
        var result = await FetchPageAsync(page, token);

        if (!result.IsError && result.Value.Items.Count == 0 && page > 1)
        {
            page = Math.Max(result.Value.TotalPages, 1);
            result = await FetchPageAsync(page, token);
            index = int.MaxValue;
        }

        if (await WasOvertakenAsync(visit, token))
        {
            return;
        }

        if (result.IsError)
        {
            _listLoading = false;
            _listFailed = true;
            _list = null;
            await ReloadAsync();
            return;
        }

        var items = result.Value.Items.ToList();
        var stayed = items.FindIndex(item => item.BowlerId == savedId);
        var next = stayed >= 0 ? stayed + 1 : index;
        var target = next < items.Count ? items[next].BowlerId : null;
        var shown = result.Value;

        if (target is null && shown.HasNextPage)
        {
            var following = await FetchPageAsync(page + 1, token);

            if (await WasOvertakenAsync(visit, token))
            {
                return;
            }

            if (!following.IsError && following.Value.Items.Count > 0)
            {
                shown = following.Value;
                page++;
                target = shown.Items.First().BowlerId;
            }
        }

        await ShowAdvancedAsync(shown, page, savedId, target);
    }

    private async Task StayOnSavedAsync(int visit, bool reloadList)
    {
        if (reloadList)
        {
            await LoadListAsync();
        }

        if (IsStillOpen(visit))
        {
            await ReloadAsync();
        }
    }

    // True when the person moved on, or a newer load took the list, while a page was being fetched.
    private async Task<bool> WasOvertakenAsync(int visit, CancellationToken token)
    {
        if (!IsStillOpen(visit))
        {
            await ReplaceAbandonedListAsync(token);
            return true;
        }

        if (token.IsCancellationRequested)
        {
            await ReloadAsync();
            return true;
        }

        return false;
    }

    private Task ShowAdvancedAsync(
        PaginationResponse<BowlerAddressListItemResponse> shown, int page, string savedId, string? target)
    {
        _list = shown;
        _listLoading = false;
        _listFailed = false;
        _loaded = (_filter, page);

        if (target is not null)
        {
            Navigation.NavigateTo(BowlerAddressesModule.Href(_filter, page, target));
            return Task.CompletedTask;
        }

        Toasts.Show("End of the list", "That was the last bowler in this list.", NotifySeverity.Info);

        if (page != _pageNumber)
        {
            Navigation.NavigateTo(BowlerAddressesModule.Href(_filter, page, savedId), replace: true);
        }

        return ReloadAsync();
    }

    // The person opened another bowler while the next one was being found. Opening one does not load the list, and the
    // fetch just dropped had replaced whatever was loading it. A cancelled token means a newer load owns the list.
    private async Task ReplaceAbandonedListAsync(CancellationToken token)
    {
        if (token.IsCancellationRequested || _isDisposed || !IsAtThisPage())
        {
            return;
        }

        await LoadListAsync();
        OpenFirstWhenNoneChosen();
    }

    private async Task SkipAsync()
    {
        if (_bowler is not { } bowler || _list is not { } list
            || await FindSkipTargetAsync(bowler.BowlerId, list) is not var (target, page))
        {
            return;
        }

        if (target is null || target == bowler.BowlerId)
        {
            Toasts.Show("Nothing to skip to", "This list has no other bowler.", NotifySeverity.Info);
            return;
        }

        if (_editState != AddressEditState.TextEdited)
        {
            // A dropped choice is not worth a prompt.
            _editState = AddressEditState.Clean;
        }

        Navigation.NavigateTo(BowlerAddressesModule.Href(_filter, page, target));
    }

    // Null when there is nothing more to do: the person moved on, or the next page did not load.
    private async Task<(string? BowlerId, int Page)?> FindSkipTargetAsync(
        string bowlerId, PaginationResponse<BowlerAddressListItemResponse> list)
    {
        var visit = _visit;
        var items = list.Items.ToList();
        var index = IndexOf(bowlerId);

        if (index + 1 < items.Count)
        {
            // Not in the list gives -1, so the first row.
            return (items[index + 1].BowlerId, _pageNumber);
        }

        // The next page, or round to the start.
        var page = index >= 0 && list.HasNextPage ? _pageNumber + 1 : 1;

        if (page == _pageNumber)
        {
            return (items.FirstOrDefault()?.BowlerId, page);
        }

        var token = Restart(ref _skipWork);
        var result = await FetchPageAsync(page, token);

        if (token.IsCancellationRequested || !IsStillOpen(visit))
        {
            return null;
        }

        if (result.IsError)
        {
            Toasts.Show("Could not skip", "The next bowler could not be loaded.", NotifySeverity.Error);
            return null;
        }

        return (result.Value.Items.FirstOrDefault()?.BowlerId, page);
    }

    private async Task ResendAsync()
    {
        if (_isResending || _bowler is not { } bowler)
        {
            return;
        }

        _isResending = true;
        _notice = null;
        var visit = _visit;

        var result = await Executor.ExecuteAsync(
            ApiName, "ResendBowlerAddress", ct => BowlersApi.ResendBowlerAddressAsync(bowler.BowlerId, ct),
            CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        if (!IsStillOpen(visit))
        {
            await ReportLeftResendAsync(bowler.BowlerId, bowler.BowlerName, result.IsError);
            return;
        }

        if (result.IsError)
        {
            _isResending = false;
            await HandleResendErrorAsync(visit, result.FirstError);
            return;
        }

        // The form stays locked until the reload replaces it.
        Toasts.Show("Send queued", QueuedMessage(bowler.BowlerName), NotifySeverity.Success);
        await RefreshAsync();

        if (IsStillOpen(visit))
        {
            await ReloadAsync();
        }
    }

    private static string QueuedMessage(string bowlerName) => bowlerName + "'s address will be sent to the software.";

    private Task ReportLeftResendAsync(string bowlerId, string bowlerName, bool failed)
        => failed
            ? ReportLeftBowlerAsync(bowlerId, "Send not queued", bowlerName + "'s address may not have been queued.", NotifySeverity.Error)
            : ReportLeftBowlerAsync(bowlerId, "Send queued", QueuedMessage(bowlerName), NotifySeverity.Success);

    private async Task HandleResendErrorAsync(int visit, Error error)
    {
        switch (error.Type)
        {
            case ErrorType.Conflict:
                await RefreshAsync();

                if (IsStillOpen(visit))
                {
                    await ReloadWithNoticeAsync(new(null, error.Description));
                }

                break;
            case ErrorType.NotFound:
                await ShowGoneAsync();
                break;
            case ErrorType.Validation:
                _notice = new(null, error.Description);
                break;
            default:
                _notice = new(null, "The address may or may not have been queued. Reload to check.", OfferReload: true);
                break;
        }
    }

    private int IndexOf(string bowlerId)
        => _list?.Items.ToList().FindIndex(item => item.BowlerId == bowlerId) ?? -1;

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
        Cancel(ref _listWork);
        Cancel(ref _panelWork);
        Cancel(ref _lookupWork);
        Cancel(ref _countsWork);
        Cancel(ref _skipWork);
    }
}