using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Humanizer;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;
using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;
using Neba.Api.Contracts.Security;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments;

namespace Neba.Website.Server.Management.Seasons.OilPatterns;

/// <summary>One oil pattern and the tournaments using it.</summary>
public sealed partial class OilPatternRecord : ComponentBase, IDisposable
{
    private enum RecordStatus { Loading, Loaded, NotFound, Failed }

    private const string ApiName = "OilPatterns";

    private CancellationTokenSource? _loadWork;
    private string? _loadedId;
    private OilPatternRecordResponse? _record;
    private OilPatternFormModel _model = new();
    private EditContext? _editContext;
    private IReadOnlyCollection<OilPatternKegelWarningResponse> _warnings = [];
    private RecordStatus _status;
    private string? _saveError;
    private string? _deleteError;
    private bool _offerReload;
    private bool _isDeleteUnsure;
    private bool _isSaveUnsure;
    private bool _canEdit;
    private bool _canDelete;
    private bool _isDirty;
    private bool _isBusy;
    private bool _isConfirmingDelete;
    private bool _isDisposed;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IOilPatternsApi PatternsApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    [Inject] private OilPatternWarningHandoff Handoff { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The pattern to show.</summary>
    [Parameter]
    public string OilPatternId { get; set; } = string.Empty;

    private string? BlockedReason
        => _record is { Tournaments.Count: > 0 }
            ? "Used by " + "tournament".ToQuantity(_record.Tournaments.Count)
            : null;

    private static string Dates(DateOnly start, DateOnly end)
    {
        var last = end.ToString("MMM d, yyyy", DisplayCulture.English);
        return start == end ? last : start.ToString("MMM d", DisplayCulture.English) + " to " + last;
    }

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks", Justification = "The cascading authentication state is the Blazor way to read the user.")]
    protected override async Task OnInitializedAsync()
    {
        var user = (await AuthenticationState).User;
        _canEdit = (await Authorization.AuthorizeAsync(user, Permissions.EditOilPatterns.PolicyName)).Succeeded;
        _canDelete = (await Authorization.AuthorizeAsync(user, Permissions.DeleteOilPatterns.PolicyName)).Succeeded;
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        // The next page's address reaches this one with no ID.
        if (OilPatternId.Length == 0 || _loadedId == OilPatternId)
        {
            return Task.CompletedTask;
        }

        _warnings = Handoff.Take(OilPatternId);
        _isConfirmingDelete = false;
        return LoadAsync();
    }

    private Task LoadAsync() => ReadAsync(keepPage: false);

    // keepPage re-reads after a save without blanking the page, which would also drop focus.
    private async Task ReadAsync(bool keepPage)
    {
        var id = _loadedId = OilPatternId;
        var earlier = _loadWork;
        _loadWork = new CancellationTokenSource();
        var token = _loadWork.Token;

        if (earlier is not null)
        {
            await earlier.CancelAsync();
            earlier.Dispose();
        }

        if (!keepPage)
        {
            _status = RecordStatus.Loading;
            _record = null;
        }

        _isDirty = false;
        _isDeleteUnsure = false;
        _isSaveUnsure = false;
        _saveError = _deleteError = null;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetOilPatternRecord", ct => PatternsApi.GetOilPatternRecordAsync(id, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _record = null;
            // Validation here means the address holds something that is not an ID, so another try cannot help.
            _status = result.FirstError.Type is ErrorType.NotFound or ErrorType.Validation
                ? RecordStatus.NotFound
                : RecordStatus.Failed;
            return;
        }

        _record = result.Value;

        // A new EditContext rebuilds the whole form, which drops focus.
        if (keepPage && _editContext is not null)
        {
            _model.Load(_record);
            _editContext.MarkAsUnmodified();
        }
        else
        {
            _model = OilPatternFormModel.From(_record);
            Unsubscribe();
            _editContext = new EditContext(_model);
            _editContext.OnFieldChanged += MarkDirty;
        }

        _status = RecordStatus.Loaded;
    }

    // The fields are a child component, so a change there re-renders only them: the guard must hear of it from here.
    private void MarkDirty(object? sender, FieldChangedEventArgs args)
    {
        _isDirty = true;
        StateHasChanged();
    }

    private void Unsubscribe()
    {
        _editContext?.OnFieldChanged -= MarkDirty;
    }

    private async Task SaveAsync()
    {
        if (_isBusy || _record is not { } record)
        {
            return;
        }

        _isBusy = true;
        _saveError = _deleteError = null;
        _isDeleteUnsure = false;
        _isSaveUnsure = false;
        _warnings = [];
        var request = new UpdateOilPatternRequest
        {
            OilPatternId = record.OilPatternId,
            Version = record.Version,
            OilPattern = _model.ToInput(),
        };

        // A save is not cancelled: leaving the page must not leave its outcome unknown.
        var result = await Executor.ExecuteAsync(
            ApiName, "UpdateOilPattern",
            ct => PatternsApi.UpdateOilPatternAsync(record.OilPatternId, request, ct), CancellationToken.None);

        // Said even to someone who has left the page: the save carried on without them.
        if (!result.IsError)
        {
            Toasts.Show("Pattern Saved", "The changes were saved.", NotifySeverity.Success);
        }

        if (_isDisposed)
        {
            return;
        }

        if (!result.IsError)
        {
            _warnings = result.Value.Warnings;
            await ReadAsync(keepPage: true);
            _isBusy = false;
            return;
        }

        if (result.FirstError.Type == ErrorType.Conflict)
        {
            await ShowConflictAsync(record, result.FirstError.Description);
            _isBusy = false;
            return;
        }

        _isBusy = false;

        if (RefusalMessage(result.FirstError) is { } refusal)
        {
            _saveError = refusal;
            _offerReload = false;
            return;
        }

        switch (result.FirstError.Type)
        {
            case ErrorType.NotFound:
                _record = null;
                _isDirty = false;
                _status = RecordStatus.NotFound;
                break;
            case ErrorType.Validation:
                _saveError = result.FirstError.Description;
                _offerReload = false;
                break;
            default:
                _isSaveUnsure = true;
                _saveError = "The save may or may not have gone through. Reload to check. Reloading replaces what you typed, so copy anything you need first.";
                _offerReload = true;
                break;
        }
    }

    // Two things conflict: someone else's change, which a reload fixes, and a Kegel ID another pattern has,
    // which it does not. Only the first moves the version.
    private async Task ShowConflictAsync(OilPatternRecordResponse record, string description)
    {
        var fresh = await Executor.ExecuteAsync(
            ApiName, "GetOilPatternRecord",
            ct => PatternsApi.GetOilPatternRecordAsync(record.OilPatternId, ct), CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        _offerReload = fresh.IsError || fresh.Value.Version != record.Version;
        _saveError = _offerReload
            ? "Someone else may have changed this pattern. Reloading replaces what you typed, so copy anything you need first."
            : description;
    }

    // Null when the answer does not say whether the change happened.
    private static string? RefusalMessage(Error error)
        => error switch
        {
            _ when error.IsPermissionRefusal => "You do not have permission to do this.",
            _ when error.IsTooManyRequests => error.Description,
            _ => null
        };

    private async Task DeleteAsync()
    {
        if (_isBusy || _record is not { } record)
        {
            return;
        }

        _isBusy = true;
        _saveError = _deleteError = null;
        _isDeleteUnsure = false;

        var result = await Executor.ExecuteAsync(
            ApiName, "DeleteOilPattern",
            ct => PatternsApi.DeleteOilPatternAsync(record.OilPatternId, ct), CancellationToken.None);

        if (!result.IsError)
        {
            Toasts.Show("Pattern Deleted", record.Name + " was deleted.", NotifySeverity.Success);
        }

        if (_isDisposed)
        {
            return;
        }

        _isBusy = false;
        _isConfirmingDelete = false;

        if (!result.IsError)
        {
            _isDirty = false;
            Navigation.NavigateTo(OilPatternsModule.Route);
            return;
        }

        if (result.FirstError.Type != ErrorType.Conflict)
        {
            _deleteError = result.FirstError.Type == ErrorType.Validation
                ? result.FirstError.Description
                : RefusalMessage(result.FirstError);
            _isDeleteUnsure = _deleteError is null;
            return;
        }

        _deleteError = result.FirstError.Description;

        var fresh = await Executor.ExecuteAsync(
            ApiName, "GetOilPatternRecord",
            ct => PatternsApi.GetOilPatternRecordAsync(record.OilPatternId, ct), CancellationToken.None);

        // Only the uses: taking the new version would let the typed input overwrite someone's change.
        if (!_isDisposed && !fresh.IsError && _record is not null)
        {
            _record = _record with { Tournaments = fresh.Value.Tournaments };
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        Unsubscribe();
        _loadWork?.Cancel();
        _loadWork?.Dispose();
    }
}