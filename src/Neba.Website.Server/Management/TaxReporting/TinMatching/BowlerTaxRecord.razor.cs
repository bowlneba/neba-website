using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.ChangeLegalName;
using Neba.Api.Contracts.TaxReporting.GetTaxProfile;
using Neba.Api.Contracts.TaxReporting.ReturnToSoftware;
using Neba.Api.Contracts.TaxReporting.VerifyTinManually;
using Neba.Website.Server.Account.TwoFactor;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Management.TaxReporting.TinMatching;

/// <summary>One bowler's name and SSN check: facts, history and the actions on it.</summary>
public sealed partial class BowlerTaxRecord : ComponentBase, IDisposable
{
    private const string ApiName = "TaxReporting";
    private const int FastTicks = 24;
    private static readonly TimeSpan FastEvery = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SlowEvery = TimeSpan.FromSeconds(60);

    private enum RecordStatus { Loading, Loaded, NotFound, Failed }

    private enum TaxAction { Check, Verify, Rename, Return }

    private sealed record ActionOption(
        TaxAction Action, string Label, string Line, string Activity, string Verb, string? BlockedReason = null, bool Primary = false);

    private sealed record HistoryLine(string Action, string By, string When, string Reason);

    private CancellationTokenSource? _loadWork;
    private CancellationTokenSource? _poll;
    private bool _isDisposed;

    private string? _loadedId;
    private TaxProfileResponse? _profile;
    private RecordStatus _status;
    private bool _canVerify;
    private bool _canViewAddress;
    private bool _canVerifyAddress;
    private bool _isAddressDirty;
    private bool _isBusy;
    private bool _isDirty;
    private bool _isConfirmingCancel;
    private string? _notice;
    private string? _retryAt;
    private string? _verifiedAt;
    private IReadOnlyList<HistoryLine> _history = [];

    private TaxAction? _openAction;
    private EditContext? _editContext;
    private string _formTitle = string.Empty;
    private string _formLine = string.Empty;
    private string _activity = "This action";
    private string _verb = "continue";
    private RecentCodeGate? _gate;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ITaxReportingApi TaxReportingApi { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;
    [Inject] private IClientTimeZoneService TimeZone { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;

    /// <summary>"filing" when opened from 1099 Filing.</summary>
    [SupplyParameterFromQuery(Name = "from")]
    public string? From { get; set; }

    /// <summary>The year to go back to.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    /// <summary>The form to go back to; absent means 1099-MISC.</summary>
    [SupplyParameterFromQuery(Name = "form")]
    public string? Form { get; set; }

    private bool IsFromFiling => From == TaxFilingModule.Origin;

    private string BackHref => IsFromFiling ? TaxFilingModule.Href(Year, Form) : TaxEarningsModule.Route;

    private string BackText => IsFromFiling ? "Back to 1099 Filing" : "Back to Earnings";

    /// <summary>The bowler to show.</summary>
    [Parameter]
    public string BowlerId { get; set; } = string.Empty;

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks",
        Justification = "Blazor supplies this task for the component to await.")]
    protected override async Task OnInitializedAsync()
    {
        var state = await AuthenticationState;
        _canVerify = (await Authorization.AuthorizeAsync(state.User, Permissions.VerifyTin.PolicyName)).Succeeded;
        _canViewAddress = (await Authorization.AuthorizeAsync(state.User, Permissions.ViewBowlerAddresses.PolicyName)).Succeeded;
        _canVerifyAddress = (await Authorization.AuthorizeAsync(state.User, Permissions.VerifyBowlerAddresses.PolicyName)).Succeeded;
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        if (_loadedId == BowlerId)
        {
            return Task.CompletedTask;
        }

        Stop(ref _poll);
        CloseForm();
        _profile = null;
        _notice = null;
        _isAddressDirty = false;
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        var token = Restart(ref _loadWork);
        var id = _loadedId = BowlerId;
        _status = RecordStatus.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxProfile", ct => TaxReportingApi.GetTaxProfileAsync(id, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            // A badly formed id answers 400.
            _status = result.FirstError.Type is ErrorType.NotFound or ErrorType.Validation
                ? RecordStatus.NotFound
                : RecordStatus.Failed;
            return;
        }

        await ShowAsync(result.Value);
        _status = RecordStatus.Loaded;
    }

    // Reads the record again in place. It never touches an open form or what is typed in it.
    private async Task RefreshAsync()
    {
        var token = Restart(ref _loadWork);
        var id = BowlerId;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetTaxProfile", ct => TaxReportingApi.GetTaxProfileAsync(id, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            if (result.FirstError.Type == ErrorType.NotFound)
            {
                CloseForm();
                Stop(ref _poll);
                _profile = null;
                _status = RecordStatus.NotFound;
                StateHasChanged();
            }

            return;
        }

        await ShowAsync(result.Value);
        StateHasChanged();
    }

    // A timed read, which says so when the answer has arrived.
    private async Task PollOnceAsync()
    {
        var id = BowlerId;
        var before = _profile?.Status;
        await RefreshAsync();

        if (before == TinStatusValues.Pending
            && _profile is { } profile
            && profile.BowlerId == id
            && profile.Status != TinStatusValues.Pending)
        {
            ShowResult(profile.Status);
        }
    }

    private async Task ShowAsync(TaxProfileResponse profile)
    {
        _profile = profile;
        _retryAt = profile.CanTryAgainAtUtc is { } retry ? await LocalAsync(retry) : null;
        _verifiedAt = profile.Verification is { } verification ? await LocalAsync(verification.AtUtc) : null;

        List<HistoryLine> history = [];

        foreach (var entry in profile.History)
        {
            history.Add(new(TinMatchingDisplay.ActionLabel(entry.Action), entry.ByName, await LocalAsync(entry.AtUtc), entry.Reason));
        }

        _history = history;
        UpdatePolling();
    }

    private async Task<string> LocalAsync(DateTimeOffset utc) => TinMatchingDisplay.When(await TimeZone.ToLocalAsync(utc));

    private List<ActionOption> BuildActions()
    {
        if (!_canVerify || _profile is not { } profile
            || profile.Status is TinStatusValues.Pending or TinStatusValues.NoSsn)
        {
            return [];
        }

        var failed = profile.Status == TinStatusValues.Failed;
        List<ActionOption> actions = [];

        if (failed || profile.Status == TinStatusValues.Unverified)
        {
            actions.Add(CheckOption(profile, failed));
        }

        if (failed)
        {
            actions.Add(new(TaxAction.Verify, "Mark as verified",
                "You checked the name and SSN yourself, for example against a signed W-9. Nothing is sent. The Software can no longer overwrite them.",
                "Marking a bowler as verified", "mark as verified"));
        }

        actions.Add(new(TaxAction.Rename, "Change name",
            "Use the name on the bowler's Social Security card, and put the name they go by in Nickname. A new legal name needs a new check.",
            "Changing a name", "change the name"));

        if (profile.Owner != NameOwnerValues.Software || failed)
        {
            actions.Add(ReturnOption(profile));
        }

        return actions;
    }

    private ActionOption CheckOption(TaxProfileResponse profile, bool failed)
    {
        var noTries = _retryAt is null ? "No tries left." : "No tries left. You can try again " + _retryAt + ".";

        return new(TaxAction.Check, failed ? "Check again" : "Check with the IRS",
            "Sends the name and SSN to TaxBandits. Uses one try.", "Checking", "check",
            profile.TriesLeft > 0 ? null : noTries, Primary: true);
    }

    private static ActionOption ReturnOption(TaxProfileResponse profile)
    {
        var noRecord = profile.HasSoftwareRecord ? null : "This bowler has no record in the Software.";

        if (profile.Owner == NameOwnerValues.Software)
        {
            return new(TaxAction.Return, "Fetch from Software again",
                "Fixed the name or SSN in the Software? This brings it over now. Used tries still count.",
                "Fetching from the Software", "fetch from the Software", noRecord);
        }

        var replaced = profile.Owner == NameOwnerValues.Website ? "name and SSN" : "name";

        return new(TaxAction.Return, "Use the Software's record",
            $"Replaces the website's {replaced} with the Software's. The bowler goes back to Unverified. Used tries still count.",
            "Using the Software's record", "use the Software's record", noRecord);
    }

    private Task ChooseAsync(ActionOption option)
    {
        if (option.Action == TaxAction.Check)
        {
            return CheckAsync();
        }

        OpenForm(option);
        return Task.CompletedTask;
    }

    private async Task CheckAsync()
    {
        if (_isBusy || _profile is not { } profile)
        {
            return;
        }

        _isBusy = true;
        _notice = null;
        var id = profile.BowlerId;

        // Not cancelled: a try may already be spent when the person leaves.
        var result = await Executor.ExecuteAsync(
            ApiName, "CheckTin", ct => TaxReportingApi.CheckTinAsync(id, ct), CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        if (result.IsError)
        {
            _notice = TinMatchingDisplay.ErrorText(result.FirstError);
        }
        else
        {
            ShowResult(result.Value.Status);
        }

        await RefreshAsync();
        _isBusy = false;
    }

    private void OpenForm(ActionOption option)
    {
        CloseForm();
        _notice = null;

        ReasonFormModel model = option.Action == TaxAction.Rename
            ? new LegalNameFormModel
            {
                FirstName = _profile!.FirstName,
                MiddleName = _profile.MiddleName,
                Nickname = _profile.Nickname,
                LastName = _profile.LastName,
                Suffix = _profile.Suffix,
            }
            : new ReasonFormModel();

        _editContext = new EditContext(model);
        _editContext.OnFieldChanged += MarkDirty;
        _openAction = option.Action;
        _formTitle = option.Label;
        _formLine = option.Line;
        _activity = option.Activity;
        _verb = option.Verb;
    }

    private void MarkDirty(object? sender, FieldChangedEventArgs args)
    {
        _isDirty = true;
        StateHasChanged();
    }

    private void Cancel()
    {
        if (_isDirty)
        {
            _isConfirmingCancel = true;
            return;
        }

        CloseForm();
    }

    private void CloseForm()
    {
        _editContext?.OnFieldChanged -= MarkDirty;

        _editContext = null;
        _openAction = null;
        _isDirty = false;
        _isConfirmingCancel = false;
    }

    private async Task SaveAsync()
    {
        if (_isBusy || _gate is null || _openAction is not { } action || _editContext is null || _profile is not { } profile)
        {
            return;
        }

        _isBusy = true;
        _notice = null;

        // Built once, so the run after a two-factor code sends the same request.
        var send = BuildSend(action, profile, (ReasonFormModel)_editContext.Model);
        var result = await _gate.RunAsync(send, CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        _isBusy = false;

        if (!result.IsError)
        {
            CloseForm();
            Toasts.Show("Saved", action switch
            {
                TaxAction.Verify => "Marked as verified.",
                TaxAction.Rename => "Name saved.",
                _ => "The website is fetching the Software's record. Reload in a moment.",
            }, NotifySeverity.Success);
            await RefreshAsync();
            return;
        }

        var error = result.FirstError;

        if (error.Type == ErrorType.NotFound)
        {
            CloseForm();
            _profile = null;
            _status = RecordStatus.NotFound;
            return;
        }

        // A cancelled code prompt keeps the form and says why nothing was saved.
        _notice = error.IsRecentCodeRequired ? error.Description : TinMatchingDisplay.ErrorText(error);

        if (error.Type == ErrorType.Conflict)
        {
            await RefreshAsync();

            if (BuildActions().All(option => option.Action != action))
            {
                CloseForm();
            }
        }
    }

    private Func<CancellationToken, Task<ErrorOr<Success>>> BuildSend(
        TaxAction action, TaxProfileResponse profile, ReasonFormModel model)
    {
        var id = profile.BowlerId;

        if (action == TaxAction.Verify)
        {
            var verify = new VerifyTinManuallyRequest
            {
                BowlerId = id,
                Verification = new() { Reason = model.Reason, Version = profile.Version },
            };

            return token => Executor.ExecuteAsync(
                ApiName, "VerifyTinManually", ct => TaxReportingApi.VerifyTinManuallyAsync(id, verify, ct), token);
        }

        if (action == TaxAction.Rename)
        {
            var name = (LegalNameFormModel)model;
            var rename = new ChangeLegalNameRequest
            {
                BowlerId = id,
                LegalName = new()
                {
                    FirstName = name.FirstName,
                    MiddleName = string.IsNullOrWhiteSpace(name.MiddleName) ? null : name.MiddleName,
                    LastName = name.LastName,
                    Suffix = string.IsNullOrWhiteSpace(name.Suffix) ? null : name.Suffix,
                    Nickname = string.IsNullOrWhiteSpace(name.Nickname) ? null : name.Nickname,
                    Reason = name.Reason,
                    Version = profile.Version,
                },
            };

            return token => Executor.ExecuteAsync(
                ApiName, "ChangeLegalName", ct => TaxReportingApi.ChangeLegalNameAsync(id, rename, ct), token);
        }

        var give = new ReturnToSoftwareRequest
        {
            BowlerId = id,
            NameOwner = new() { Owner = NameOwnerValues.Software, Reason = model.Reason, Version = profile.Version },
        };

        return token => Executor.ExecuteAsync(
            ApiName, "ReturnToSoftware", ct => TaxReportingApi.ReturnToSoftwareAsync(id, give, ct), token);
    }

    private void ShowResult(string status)
    {
        var (message, severity) = TinMatchingDisplay.Result(status);
        Toasts.Show("Name and SSN check", message, severity);
    }

    // Every 5 seconds for 2 minutes, then every 60.
    private void UpdatePolling()
    {
        if (_isDisposed || _profile?.Status != TinStatusValues.Pending)
        {
            Stop(ref _poll);
            return;
        }

        if (_poll is null)
        {
            _poll = new CancellationTokenSource();
            _ = PollAsync(_poll.Token);
        }
    }

    private async Task PollAsync(CancellationToken token)
    {
        try
        {
            using var timer = new PeriodicTimer(FastEvery, TimeProvider);
            var ticks = 0;

            while (await timer.WaitForNextTickAsync(token))
            {
                if (++ticks == FastTicks)
                {
                    timer.Period = SlowEvery;
                }

                await InvokeAsync(() => _isBusy ? Task.CompletedTask : PollOnceAsync());
            }
        }
        catch (OperationCanceledException)
        {
            // The status changed or the page closed.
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
        Stop(ref _poll);
    }
}