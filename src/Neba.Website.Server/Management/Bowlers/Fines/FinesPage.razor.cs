using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.RecordFinePayment;
using Neba.Api.Contracts.Security;
using Neba.Website.Server.Fines;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Management.Bowlers.Fines;

/// <summary>The fines given or paid in one year, and every unpaid one.</summary>
public sealed partial class FinesPage : ComponentBase, IDisposable
{
    private const string ApiName = "Fines";
    private const int PageSize = 25;

    private static readonly IReadOnlyList<string?> Statuses =
        [null, FineStatusValues.Unpaid, FineStatusValues.Paid, FineStatusValues.Waived];

    private sealed record OpenDialog(BowlerFineResponse Fine, bool Undoes);

    private CancellationTokenSource? _work;
    private bool _isDisposed;

    private FineListQuery? _query;
    private PaginationResponse<BowlerFineResponse>? _list;
    private bool _hasFailed;
    private OpenDialog? _dialog;
    private string? _changedId;
    private bool _mayRecordPayment;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IFinesApi FinesApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;

    [CascadingParameter] private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The year in the address; none means the current one.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public string? Year { get; set; }

    /// <summary>The status in the address; none means all.</summary>
    [SupplyParameterFromQuery(Name = "status")]
    public string? Status { get; set; }

    /// <summary>The page in the address; none means the first.</summary>
    [SupplyParameterFromQuery(Name = "page")]
    public string? Page { get; set; }

    private DateOnly Today => DateOnly.FromDateTime(EasternTime.From(TimeProvider.GetUtcNow()).DateTime);

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks", Justification = "The cascading authentication state is the Blazor way to read the user.")]
    protected override async Task OnInitializedAsync()
        => _mayRecordPayment = (await AuthenticationState).User.HasAnyPermission([Permissions.RecordFinePayments]);

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        // On the way to another portal page, this one still hears the new address.
        if (!IsAtThisPage())
        {
            return Task.CompletedTask;
        }

        var query = FineListQuery.Parse(Year, Status, Page, Today.Year);

        if (query == _query)
        {
            return Task.CompletedTask;
        }

        // Back and Forward change the list under an open dialog.
        CloseDialog();
        return LoadAsync(query);
    }

    private bool IsAtThisPage()
        => string.Equals(Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, FinesModule.Route, StringComparison.OrdinalIgnoreCase);

    private bool MayMarkPaid(BowlerFineResponse fine) => _mayRecordPayment && fine.Status == FineStatusValues.Unpaid;

    // A payment at a tournament is undone on that tournament's page.
    private bool MayUndo(BowlerFineResponse fine)
        => _mayRecordPayment && fine.Status == FineStatusValues.Paid && fine.PaidTournamentId is null;

    private static string About(BowlerFineResponse fine) => fine.BowlerName + ", " + fine.Name;

    private static string? PillClass(string status)
        => status switch
        {
            FineStatusValues.Unpaid => "mgmt-pill-warn",
            FineStatusValues.Paid => "mgmt-pill-good",
            _ => null,
        };

    private static string UndoMessage(BowlerFineResponse fine)
        => "The " + FineDisplay.Money(fine.Amount) + " fine for " + fine.BowlerName + " (" + fine.Name + ") goes back to unpaid.";

    // "No waived fines in 2026." The unpaid list is every year's, so it names no year.
    private string NothingToShow
    {
        get
        {
            var fines = _query?.Status is { } status ? status.ToLower(DisplayCulture.English) + " fines" : "fines";

            return _query is { IsEveryYear: false } query ? $"No {fines} in {query.Year}." : $"No {fines}.";
        }
    }

    private string PageHref(int page) => (_query! with { Page = page }).ToHref();

    private void ChooseYear(ChangeEventArgs change)
    {
        if (int.TryParse(change.Value as string, NumberStyles.None, CultureInfo.InvariantCulture, out var year))
        {
            Navigation.NavigateTo((_query! with { Year = year, Page = 1 }).ToHref());
        }
    }

    private async Task LoadAsync(FineListQuery query)
    {
        var token = RestartWork();

        // The rows stay while the person pages through one list, or after a save.
        if (_query is null || query with { Page = 1 } != _query with { Page = 1 })
        {
            _list = null;
        }

        _query = query;
        _hasFailed = false;
        ShowChanges();

        var result = await Executor.ExecuteAsync(
            ApiName, "ListFines", ct => FinesApi.ListFinesAsync(query.Year, query.Status, query.Page, PageSize, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _list = null;
            _hasFailed = true;
            ShowChanges();
            return;
        }

        var lastPage = Math.Max(result.Value.TotalPages, 1);

        if (query.Page > lastPage)
        {
            // Marking the last fine on a page paid can empty it. Never navigate after the person has left.
            if (IsAtThisPage())
            {
                _list = null;
                Navigation.NavigateTo((query with { Page = lastPage }).ToHref(), replace: true);
            }

            return;
        }

        _list = result.Value;
        ShowChanges();
    }

    private void OpenMarkPaid(BowlerFineResponse fine) => _dialog = new(fine, Undoes: false);

    private void OpenUndo(BowlerFineResponse fine) => _dialog = new(fine, Undoes: true);

    private void CloseDialog() => _dialog = null;

    private Task ReloadAsync()
    {
        CloseDialog();
        return _query is null ? Task.CompletedTask : LoadAsync(_query);
    }

    private async Task<ErrorOr<Success>> MarkPaidAsync(BowlerFineResponse fine, FinePaymentEntry entry)
    {
        var request = new RecordFinePaymentRequest { FineId = fine.Id, Version = fine.Version, Payment = new FinePaymentInput { PaidOn = entry.PaidOn } };
        var paid = await Executor.ExecuteAsync(ApiName, "RecordFinePayment", ct => FinesApi.RecordFinePaymentAsync(fine.Id, request, ct), CancellationToken.None);

        return paid.IsError ? paid : await FinishAsync(fine.Id, "Fine Paid", "Fine for " + fine.BowlerName + " marked paid.");
    }

    private async Task<ErrorOr<Success>> UndoAsync(BowlerFineResponse fine)
    {
        var undone = await Executor.ExecuteAsync(ApiName, "UndoFinePayment", ct => FinesApi.UndoFinePaymentAsync(fine.Id, fine.Version, ct), CancellationToken.None);

        return undone.IsError ? undone : await FinishAsync(fine.Id, "Payment Undone", "Fine for " + fine.BowlerName + " is unpaid again.");
    }

    private async Task<ErrorOr<Success>> FinishAsync(string changedId, string title, string message)
    {
        _changedId = changedId;
        Toasts.Show(title, message, NotifySeverity.Success);

        if (!_isDisposed)
        {
            await ReloadAsync();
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