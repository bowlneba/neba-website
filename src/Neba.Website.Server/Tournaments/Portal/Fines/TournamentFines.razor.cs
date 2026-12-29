using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.EditFine;
using Neba.Api.Contracts.Fines.GiveFine;
using Neba.Api.Contracts.Fines.RecordFinePayment;
using Neba.Api.Contracts.Fines.WaiveFine;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments;
using Neba.Website.Server.Fines;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Tournaments.Portal.Fines;

/// <summary>One tournament's fines: what is owed, and what was paid or waived.</summary>
public sealed partial class TournamentFines : ComponentBase, IDisposable
{
    private const string ApiName = "Fines";
    private const string FineFor = "Fine for ";

    private enum DialogKind { Give, Change, MarkPaid, Waive, Delete, UndoPayment }

    private sealed record OpenDialog(DialogKind Kind, BowlerFineResponse? Fine);

    private CancellationTokenSource? _work;
    private bool _isDisposed;

    private TournamentFineLists? _lists;
    private TournamentFineRules? _rules;
    private IReadOnlyList<PortalSquad> _squads = [];
    private DateOnly _finalsDate;

    // The API's own spelling. The address can hold the ID in another case, and the fines carry this one.
    private string _tournamentId = string.Empty;
    private string? _openId;
    private bool _hasFailed;
    private OpenDialog? _dialog;
    private string? _changedId;

    private bool _mayGive;
    private bool _mayEdit;
    private bool _mayDelete;
    private bool _mayWaive;
    private bool _mayRecordPayment;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IFinesApi FinesApi { get; set; } = default!;
    [Inject] private ITournamentsApi TournamentsApi { get; set; } = default!;
    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;

    [CascadingParameter] private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The tournament's ID, from the address.</summary>
    [Parameter]
    public string Id { get; set; } = string.Empty;

    private string? UnpaidSummary
    {
        get
        {
            if (_lists is not { Unpaid.Count: > 0 } lists)
            {
                return null;
            }

            var summary = FineDisplay.Count(lists.Unpaid.Count) + ", " + FineDisplay.Money(lists.UnpaidTotal) + ".";

            return lists.Unpaid.All(IsFromHere)
                ? summary
                : summary + " Includes fines from other tournaments owed by bowlers registered here.";
        }
    }

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks", Justification = "The cascading authentication state is the Blazor way to read the user.")]
    protected override async Task OnInitializedAsync()
    {
        _openId = Id;
        var user = (await AuthenticationState).User;
        _mayGive = user.HasAnyPermission([Permissions.GiveFines]);
        _mayEdit = user.HasAnyPermission([Permissions.EditFines]);
        _mayDelete = user.HasAnyPermission([Permissions.DeleteFines]);
        _mayWaive = user.HasAnyPermission([Permissions.WaiveFines]);
        _mayRecordPayment = user.HasAnyPermission([Permissions.RecordFinePayments]);

        await LoadAsync();
    }

    // Blazor can reuse the page for another tournament. The load cancels the one before it.
    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        if (Id == _openId)
        {
            return Task.CompletedTask;
        }

        _openId = Id;
        _lists = null;
        _rules = null;
        _squads = [];
        _dialog = null;
        _changedId = null;

        return LoadAsync();
    }

    private bool IsFromHere(BowlerFineResponse fine) => fine.GivenTournamentId == _tournamentId;

    private bool IsPaidHere(BowlerFineResponse fine) => fine.Status == FineStatusValues.Paid && fine.PaidTournamentId == _tournamentId;

    private static string About(BowlerFineResponse fine) => fine.BowlerName + ", " + fine.Name;

    private static string DeleteMessage(BowlerFineResponse fine)
        => "Delete the " + FineDisplay.Money(fine.Amount) + " fine for " + fine.BowlerName + " (" + fine.Name
            + ")? Do this only for a fine entered by mistake. To let a bowler off, waive it.";

    private static string UndoMessage(BowlerFineResponse fine)
        => "The " + FineDisplay.Money(fine.Amount) + " fine for " + fine.BowlerName + " (" + fine.Name
            + ") goes back to unpaid, and comes off this tournament's income.";

    // No call needs another's answer, so all four run at once. The rows stay on the page while a later load runs.
    private async Task LoadAsync()
    {
        var token = RestartWork();
        _hasFailed = false;
        ShowChanges();

        var tournamentTask = TournamentLoader.LoadAsync(Id, token);
        var squadsTask = Executor.ExecuteAsync("Tournaments", "ListSquads", ct => TournamentsApi.ListSquadsAsync(Id, ct), token);
        var hereTask = Executor.ExecuteAsync(ApiName, "ListTournamentFines", ct => FinesApi.ListTournamentFinesAsync(Id, ct), token);
        var outstandingTask = Executor.ExecuteAsync(ApiName, "ListOutstandingFines", ct => FinesApi.ListOutstandingFinesAsync(Id, ct), token);
        await Task.WhenAll(tournamentTask, squadsTask, hereTask, outstandingTask);

        var tournament = await tournamentTask;
        var squads = await squadsTask;
        var here = await hereTask;
        var outstanding = await outstandingTask;

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (tournament.IsError || squads.IsError || here.IsError || outstanding.IsError)
        {
            // Old rows could show a fine as unpaid that was just paid.
            _lists = null;
            _rules = null;
            _hasFailed = true;
            ShowChanges();
            return;
        }

        var today = DateOnly.FromDateTime(EasternTime.From(TimeProvider.GetUtcNow()).DateTime);

        _tournamentId = tournament.Value.Id;
        _rules = TournamentFineRules.For(tournament.Value.Status, tournament.Value.StartDate, today);
        _finalsDate = today < tournament.Value.EndDate ? today : tournament.Value.EndDate;
        _squads = PortalSquad.ListFrom(squads.Value.Items);
        _lists = TournamentFineLists.From(here.Value.Items, outstanding.Value.Items);
        ShowChanges();
    }

    private void Open(DialogKind kind, BowlerFineResponse? fine = null) => _dialog = new(kind, fine);

    private void CloseDialog() => _dialog = null;

    private Task ReloadAsync()
    {
        CloseDialog();
        return LoadAsync();
    }

    private async Task<ErrorOr<Success>> GiveAsync(FineFormEntry entry)
    {
        var request = new GiveFineRequest { TournamentId = Id, BowlerId = entry.BowlerId, Fine = entry.Fine };
        var given = await Executor.ExecuteAsync(ApiName, "GiveFine", ct => FinesApi.GiveFineAsync(Id, request, ct), CancellationToken.None);

        return given.IsError
            ? given.Errors
            : await FinishAsync(given.Value.Id, "Fine Given", "Fine given to " + entry.BowlerName + ".");
    }

    private async Task<ErrorOr<Success>> ChangeAsync(BowlerFineResponse fine, FineFormEntry entry)
    {
        var request = new EditFineRequest { FineId = fine.Id, Version = fine.Version, Fine = entry.Fine };
        var changed = await Executor.ExecuteAsync(ApiName, "EditFine", ct => FinesApi.EditFineAsync(fine.Id, request, ct), CancellationToken.None);

        return changed.IsError ? changed : await FinishAsync(fine.Id, "Fine Changed", "Changes saved.");
    }

    private async Task<ErrorOr<Success>> MarkPaidAsync(BowlerFineResponse fine, FinePaymentEntry entry)
    {
        var request = new RecordFinePaymentRequest
        {
            FineId = fine.Id,
            Version = fine.Version,
            Payment = new FinePaymentInput { PaidOn = entry.PaidOn, TournamentId = Id, SquadId = entry.SquadId },
        };
        var paid = await Executor.ExecuteAsync(ApiName, "RecordFinePayment", ct => FinesApi.RecordFinePaymentAsync(fine.Id, request, ct), CancellationToken.None);

        return paid.IsError ? paid : await FinishAsync(fine.Id, "Fine Paid", FineFor + fine.BowlerName + " marked paid.");
    }

    private async Task<ErrorOr<Success>> WaiveAsync(BowlerFineResponse fine, string reason)
    {
        var request = new WaiveFineRequest { FineId = fine.Id, Version = fine.Version, Waiver = new FineWaiverInput { Reason = reason } };
        var waived = await Executor.ExecuteAsync(ApiName, "WaiveFine", ct => FinesApi.WaiveFineAsync(fine.Id, request, ct), CancellationToken.None);

        return waived.IsError ? waived : await FinishAsync(fine.Id, "Fine Waived", FineFor + fine.BowlerName + " waived.");
    }

    private async Task<ErrorOr<Success>> DeleteAsync(BowlerFineResponse fine)
    {
        var deleted = await Executor.ExecuteAsync(ApiName, "DeleteFine", ct => FinesApi.DeleteFineAsync(fine.Id, fine.Version, ct), CancellationToken.None);

        return deleted.IsError ? deleted : await FinishAsync(null, "Fine Deleted", FineFor + fine.BowlerName + " deleted.");
    }

    private async Task<ErrorOr<Success>> UndoAsync(BowlerFineResponse fine)
    {
        var undone = await Executor.ExecuteAsync(ApiName, "UndoFinePayment", ct => FinesApi.UndoFinePaymentAsync(fine.Id, fine.Version, ct), CancellationToken.None);

        return undone.IsError ? undone : await FinishAsync(fine.Id, "Payment Undone", FineFor + fine.BowlerName + " is unpaid again.");
    }

    private async Task<ErrorOr<Success>> FinishAsync(string? changedId, string title, string message)
    {
        _dialog = null;
        _changedId = changedId;
        Toasts.Show(title, message, NotifySeverity.Success);

        if (!_isDisposed)
        {
            await LoadAsync();
        }

        return Result.Success;
    }

    private void ShowChanges()
    {
        if (!_isDisposed)
        {
            StateHasChanged();
        }
    }

    private CancellationToken RestartWork()
    {
        StopWork();
        _work = new CancellationTokenSource();
        return _work.Token;
    }

    private void StopWork()
    {
        _work?.Cancel();
        _work?.Dispose();
        _work = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        StopWork();
    }
}