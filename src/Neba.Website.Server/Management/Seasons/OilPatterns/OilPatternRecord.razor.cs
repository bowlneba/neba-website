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
    [Inject] private AuthenticationStateProvider Authentication { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;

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
    protected override async Task OnInitializedAsync()
    {
        var user = (await Authentication.GetAuthenticationStateAsync()).User;
        _canEdit = (await Authorization.AuthorizeAsync(user, Permissions.EditOilPatterns.PolicyName)).Succeeded;
        _canDelete = (await Authorization.AuthorizeAsync(user, Permissions.DeleteOilPatterns.PolicyName)).Succeeded;
    }

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        // The next page's address reaches this one with no ID.
        if (OilPatternId.Length == 0 || _loadedId == OilPatternId)
        {
            return;
        }

        _warnings = Handoff.Take(OilPatternId);
        _isConfirmingDelete = false;
        await LoadAsync();
    }

    private async Task LoadAsync()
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

        _status = RecordStatus.Loading;
        _record = null;
        _isDirty = false;
        _saveError = _deleteError = null;

        var result = await Executor.ExecuteAsync(
            "OilPatterns", "GetOilPatternRecord", ct => PatternsApi.GetOilPatternRecordAsync(id, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _status = result.FirstError.Type == ErrorType.NotFound ? RecordStatus.NotFound : RecordStatus.Failed;
            return;
        }

        _record = result.Value;
        _model = OilPatternFormModel.From(_record);
        Unsubscribe();
        _editContext = new EditContext(_model);
        _editContext.OnFieldChanged += MarkDirty;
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
        if (_editContext is not null)
        {
            _editContext.OnFieldChanged -= MarkDirty;
        }
    }

    private async Task SaveAsync()
    {
        if (_isBusy || _record is not { } record)
        {
            return;
        }

        _isBusy = true;
        _saveError = _deleteError = null;
        _warnings = [];
        var request = new UpdateOilPatternRequest
        {
            OilPatternId = record.OilPatternId,
            Version = record.Version,
            OilPattern = _model.ToInput(),
        };

        // A save is not cancelled: leaving the page must not leave its outcome unknown.
        var result = await Executor.ExecuteAsync(
            "OilPatterns", "UpdateOilPattern",
            ct => PatternsApi.UpdateOilPatternAsync(record.OilPatternId, request, ct), CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        _isBusy = false;

        if (!result.IsError)
        {
            _warnings = result.Value.Warnings;
            Toasts.Show("Pattern Saved", "The changes were saved.", NotifySeverity.Success);
            await LoadAsync();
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
            case ErrorType.Conflict:
                _saveError = result.FirstError.Description;
                _offerReload = true;
                break;
            default:
                _saveError = "The save may or may not have gone through. Reload to check.";
                _offerReload = true;
                break;
        }
    }

    private async Task DeleteAsync()
    {
        if (_isBusy || _record is not { } record)
        {
            return;
        }

        _isBusy = true;
        _saveError = _deleteError = null;

        var result = await Executor.ExecuteAsync(
            "OilPatterns", "DeleteOilPattern",
            ct => PatternsApi.DeleteOilPatternAsync(record.OilPatternId, ct), CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        _isBusy = false;
        _isConfirmingDelete = false;

        if (!result.IsError)
        {
            _isDirty = false;
            Toasts.Show("Pattern Deleted", record.Name + " was deleted.", NotifySeverity.Success);
            Navigation.NavigateTo(OilPatternsModule.Route);
            return;
        }

        _deleteError = result.FirstError.Description;

        if (result.FirstError.Type != ErrorType.Conflict)
        {
            return;
        }

        var fresh = await Executor.ExecuteAsync(
            "OilPatterns", "GetOilPatternRecord",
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
