using ErrorOr;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Website.Server.Management.AddressChecking;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.ReferenceData;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Management.TaxReporting.TinMatching;

/// <summary>
/// The address check on a tax record. It appears for a bowler whose address is not verified, and stays for that visit
/// so the result of a save can be seen.
/// </summary>
public sealed partial class TaxRecordAddress : ComponentBase, IDisposable
{
    private const string ApiName = "Bowlers";

    private CancellationTokenSource? _loadWork;
    private CancellationTokenSource? _lookupWork;
    private bool _isDisposed;

    private uint? _seenRecordVersion;
    private BowlerAddressResponse? _bowler;
    private DateTimeOffset? _sendStatusLocal;
    private bool _show;
    private bool _failed;
    private int _panelKey;
    private AddressLookupState _lookup = AddressLookupState.NotRun;
    private AddressEditState _editState;
    private AddressNotice? _notice;
    private bool _isSaving;
    private bool _isResending;

    private IReadOnlyList<RegionOption>? _usStates;
    private IReadOnlyList<RegionOption>? _provinces;
    private bool _regionsFailed;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IBowlersApi BowlersApi { get; set; } = default!;
    [Inject] private IAddressLookupsApi LookupsApi { get; set; } = default!;
    [Inject] private IReferenceDataService ReferenceData { get; set; } = default!;
    [Inject] private IClientTimeZoneService TimeZone { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;

    /// <summary>The bowler. Key the component by it.</summary>
    [Parameter, EditorRequired] public string BowlerId { get; set; } = string.Empty;

    /// <summary>The tax record's version. A change means the bowler changed, so the address is read again.</summary>
    [Parameter, EditorRequired] public uint RecordVersion { get; set; }

    /// <summary>Whether the person may change the address.</summary>
    [Parameter, EditorRequired] public bool CanVerify { get; set; }

    /// <summary>The address was saved or queued, so the bowler changed.</summary>
    [Parameter, EditorRequired] public EventCallback OnSaved { get; set; }

    /// <summary>Whether a navigation would now lose something.</summary>
    [Parameter, EditorRequired] public EventCallback<bool> OnDirtyChanged { get; set; }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        if (_seenRecordVersion == RecordVersion)
        {
            return Task.CompletedTask;
        }

        _seenRecordVersion = RecordVersion;

        // Typing is never replaced. A save over it then answers that the bowler changed.
        return _editState == AddressEditState.Clean && !_isSaving && !_isResending ? LoadAsync() : Task.CompletedTask;
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadRegionsAsync();
            StateHasChanged();
        }
    }

    private async Task LoadAsync()
    {
        Cancel(ref _lookupWork);
        var token = Restart(ref _loadWork);
        _failed = false;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetBowlerAddress", ct => BowlersApi.GetBowlerAddressAsync(BowlerId, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            // A deceased bowler has no address to check.
            _bowler = null;
            _failed = result.FirstError.Type != ErrorType.NotFound;
            await CleanAsync();
            return;
        }

        var local = await TimeZone.ToLocalOrNullAsync(result.Value.SoftwareSendStatusAt);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _sendStatusLocal = local;
        _bowler = result.Value;
        _show = _show || result.Value.Latitude is null;
        _lookup = AddressLookupState.NotRun;
        _notice = null;
        _isSaving = false;
        _isResending = false;
        _panelKey++;
        await CleanAsync();
    }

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

    private Task EditStateChangedAsync(AddressEditState state)
    {
        _editState = state;
        return OnDirtyChanged.InvokeAsync(state != AddressEditState.Clean);
    }

    private Task CleanAsync() => EditStateChangedAsync(AddressEditState.Clean);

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
        var request = new SaveBowlerAddressRequest { BowlerId = bowler.BowlerId, Address = input };

        // A save is not cancelled: leaving the page must not leave its outcome unknown.
        var result = await Executor.ExecuteAsync(
            ApiName, "SaveBowlerAddress", ct => BowlersApi.SaveBowlerAddressAsync(bowler.BowlerId, request, ct),
            CancellationToken.None);

        if (!result.IsError)
        {
            Toasts.Show("Address saved", bowler.BowlerName + "'s address was saved.", NotifySeverity.Success);
        }

        if (_isDisposed)
        {
            if (result.IsError)
            {
                Toasts.Show("Address not saved", bowler.BowlerName + "'s address may not have saved.", NotifySeverity.Error);
            }

            return;
        }

        if (!result.IsError)
        {
            // The form stays locked until the load replaces it: it still holds the version just saved over.
            await ReloadAfterChangeAsync();
            return;
        }

        _isSaving = false;
        var error = result.FirstError;

        switch (error.Type)
        {
            case ErrorType.Conflict:
                await LoadAsync();
                _notice = new("Someone else changed this bowler first.", "It has been reloaded. Look up again.");
                break;
            case ErrorType.Validation:
                if (input.MatchToken is not null)
                {
                    // The refused match cannot be sent again.
                    ClearLookup();
                }

                _notice = new(null, error.Description);
                break;
            case ErrorType.NotFound:
                await LoadAsync();
                break;
            default:
                _notice = new(null, "The save may or may not have gone through. Reload to check.", OfferReload: true);
                break;
        }
    }

    private async Task ResendAsync()
    {
        if (_isResending || _bowler is not { } bowler)
        {
            return;
        }

        _isResending = true;
        _notice = null;

        var result = await Executor.ExecuteAsync(
            ApiName, "ResendBowlerAddress", ct => BowlersApi.ResendBowlerAddressAsync(bowler.BowlerId, ct),
            CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        if (!result.IsError)
        {
            Toasts.Show("Send queued", bowler.BowlerName + "'s address will be sent to the software.", NotifySeverity.Success);
            await ReloadAfterChangeAsync();
            return;
        }

        _isResending = false;
        _notice = result.FirstError.Type is ErrorType.Conflict or ErrorType.Validation
            ? new(null, result.FirstError.Description)
            : new(null, "The address may or may not have been queued. Reload to check.", OfferReload: true);
    }

    private async Task ReloadAfterChangeAsync()
    {
        await CleanAsync();
        await LoadAsync();
        await OnSaved.InvokeAsync();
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
        Cancel(ref _loadWork);
        Cancel(ref _lookupWork);
    }
}
