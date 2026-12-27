using System.Globalization;

using ErrorOr;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management.AddressChecking;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.ReferenceData;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.BowlingCenters;

/// <summary>One bowling center: its facts, lanes and address.</summary>
public sealed partial class BowlingCenterRecord : ComponentBase, IDisposable
{
    private enum RecordStatus { Loading, Loaded, NotFound, Failed }

    private CancellationTokenSource? _loadWork;
    private CancellationTokenSource? _lookupWork;
    private bool _isDisposed;

    private string? _loadedNumber;
    private BowlingCenterRecordResponse? _center;
    private RecordStatus _status;
    private bool _canVerify;
    private bool _isChecking;
    private int _checkKey;
    private bool _isSaving;
    private bool _isConfirmingCancel;
    private AddressLookupState _lookup = AddressLookupState.NotRun;
    private AddressEditState _editState;
    private AddressNotice? _notice;
    private IReadOnlyList<RegionOption>? _usStates;
    private bool _regionsFailed;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IBowlingCentersApi CentersApi { get; set; } = default!;
    [Inject] private IAddressLookupsApi LookupsApi { get; set; } = default!;
    [Inject] private IReferenceDataService ReferenceData { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    [Inject] private AuthenticationStateProvider Authentication { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;

    /// <summary>The center to show.</summary>
    [Parameter]
    public string CertificationNumber { get; set; } = string.Empty;

    // A number starting with x is an internal placeholder.
    private string CertificationText
        => _center!.CertificationNumber.StartsWith('x', StringComparison.Ordinal) || _center.CertificationNumber.StartsWith('X', StringComparison.Ordinal)
            ? string.Empty
            : _center.CertificationNumber;

    private Uri? WebsiteUri
        => Uri.TryCreate(_center?.Website, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? uri
                : null;

    private LaneTotals ViewTotals
        => LaneTotals.From(_center!.LaneRanges.Select(range => ((int?)range.StartLane, (int?)range.EndLane)));

    private static string Coordinate(double value) => value.ToString("F5", CultureInfo.InvariantCulture);

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        var state = await Authentication.GetAuthenticationStateAsync();
        var result = await Authorization.AuthorizeAsync(state.User, Permissions.VerifyBowlingCenterAddress.PolicyName);
        _canVerify = result.Succeeded;
    }

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (_loadedNumber != CertificationNumber)
        {
            _center = null;
            CloseForm();
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        var token = Restart(ref _loadWork);
        var number = _loadedNumber = CertificationNumber;
        _status = RecordStatus.Loading;

        var result = await Executor.ExecuteAsync(
            "BowlingCenters", "GetBowlingCenterRecord", ct => CentersApi.GetBowlingCenterRecordAsync(number, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _center = null;
            _status = result.FirstError.Type == ErrorType.NotFound ? RecordStatus.NotFound : RecordStatus.Failed;
            return;
        }

        _center = result.Value;
        _status = RecordStatus.Loaded;
    }

    private async Task CheckAddressAsync()
    {
        OpenForm();

        if (_usStates is null)
        {
            await LoadRegionsAsync();
        }
    }

    private void OpenForm()
    {
        CloseForm();
        _isChecking = true;
        _checkKey++;
    }

    private void CloseForm()
    {
        ClearLookup();
        _isChecking = false;
        _isConfirmingCancel = false;
        _editState = AddressEditState.Clean;
        _notice = null;
    }

    private void Cancel()
    {
        if (_editState == AddressEditState.Clean)
        {
            CloseForm();
            return;
        }

        _isConfirmingCancel = true;
    }

    private async Task ReloadFormAsync()
    {
        CloseForm();
        await LoadAsync();

        if (_center is not null)
        {
            OpenForm();
        }
    }

    private async Task LoadRegionsAsync()
    {
        _regionsFailed = false;
        var result = await ReferenceData.GetUsStatesAsync(CancellationToken.None);
        _usStates = result.IsError ? null : [.. result.Value.Select(state => new RegionOption(state.Code, state.Name))];
        _regionsFailed = result.IsError;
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
        Stop(ref _lookupWork);
        _lookup = AddressLookupState.NotRun;
    }

    private async Task SaveAsync(SaveBowlingCenterAddressInput input)
    {
        if (_isSaving || _center is not { } center)
        {
            return;
        }

        _isSaving = true;
        _notice = null;
        var request = new SaveBowlingCenterAddressRequest { CertificationNumber = center.CertificationNumber, Address = input };

        var result = await Executor.ExecuteAsync(
            "BowlingCenters", "SaveBowlingCenterAddress",
            ct => CentersApi.SaveBowlingCenterAddressAsync(center.CertificationNumber, request, ct),
            // A save is not cancelled: leaving the page must not leave its outcome unknown.
            CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        _isSaving = false;

        if (!result.IsError)
        {
            CloseForm();
            Toasts.Show("Address saved", center.Name + "'s address was saved.", NotifySeverity.Success);
            await LoadAsync();
            return;
        }

        switch (result.FirstError.Type)
        {
            case ErrorType.Conflict:
                await ReloadFormAsync();
                _notice = new("Someone else saved this center first.", "It has been reloaded. Look up again.");
                break;
            case ErrorType.NotFound:
                CloseForm();
                _center = null;
                _status = RecordStatus.NotFound;
                break;
            case ErrorType.Validation:
                ClearLookup();
                _notice = new(null, result.FirstError.Description);
                break;
            default:
                _notice = new(null, "The save may or may not have gone through. Reload to check.", OfferReload: true);
                break;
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
        Stop(ref _loadWork);
        Stop(ref _lookupWork);
    }
}