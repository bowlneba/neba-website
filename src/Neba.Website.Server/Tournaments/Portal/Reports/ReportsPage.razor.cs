using ErrorOr;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Tournaments.TournamentReports;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Tournaments.Portal.Reports;

/// <summary>A tournament's finals reports: print one now, or open its public copy.</summary>
public sealed partial class ReportsPage : ComponentBase, IDisposable
{
    private const string CancelledStatus = "Cancelled";

    private CancellationTokenSource? _work;
    private bool _isDisposed;
    private string? _openId;

    // The API's own spelling of the ID, for the file links.
    private string _tournamentId = string.Empty;
    private IReadOnlyList<ReportViewModel>? _reports;
    private string? _noReportsReason;
    private string? _errorMessage;
    private bool _isRefused;

    // By report segment.
    private readonly HashSet<string> _saving = [];
    private readonly Dictionary<string, string> _saveErrors = [];
    private int _refreshes;

    [Inject] private ApiExecutor Executor { get; set; } = default!;

    [Inject] private ITournamentReportsApi ReportsApi { get; set; } = default!;

    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;

    [Inject] private ToastService Toasts { get; set; } = default!;

    /// <summary>The tournament's ID, from the address.</summary>
    [Parameter]
    public string Id { get; set; } = string.Empty;

    private bool IsLoading
        => _reports is null && _noReportsReason is null && _errorMessage is null && !_isRefused;

    // Blazor can reuse the page for another tournament. The load cancels the one before it.
    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        if (Id == _openId)
        {
            return Task.CompletedTask;
        }

        _openId = Id;

        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        var token = RestartWork();
        _reports = null;
        _noReportsReason = null;
        _errorMessage = null;
        _isRefused = false;
        _saving.Clear();
        _saveErrors.Clear();
        ShowChanges();

        var tournamentTask = TournamentLoader.LoadAsync(Id, token);
        var reportsTask = Executor.ExecuteAsync("TournamentReports", "ListFinalsReports",
            ct => ReportsApi.ListFinalsReportsAsync(Id, ct), token);
        await Task.WhenAll(tournamentTask, reportsTask);

        var tournament = await tournamentTask;
        var reports = await reportsTask;

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (tournament.IsError)
        {
            _errorMessage = tournament.FirstError.Description;
        }
        else if (tournament.Value.Status == CancelledStatus)
        {
            _noReportsReason = "This tournament was cancelled, so it has no reports.";
        }
        else if (tournament.Value.TeamSize > 1)
        {
            _noReportsReason = "Reports for team tournaments are not available yet.";
        }
        else if (reports.IsError)
        {
            ShowError(reports.FirstError);
        }
        else
        {
            _tournamentId = tournament.Value.Id;
            _reports = [.. reports.Value.Items.Select(report => report.ToViewModel())];
        }

        ShowChanges();
    }

    private async Task SaveAsync(ReportViewModel report)
    {
        if (!_saving.Add(report.Report))
        {
            return;
        }

        _saveErrors.Remove(report.Report);
        var tournamentId = Id;

        // Not the load's token: the reload after another row's save must not cancel this one.
        var saved = await Executor.ExecuteAsync("TournamentReports", "SaveFinalsReport",
            ct => ReportsApi.SaveFinalsReportAsync(tournamentId, report.Report, ct), CancellationToken.None);

        if (_isDisposed || tournamentId != Id)
        {
            return;
        }

        if (saved.IsError && IsRefusal(saved.FirstError))
        {
            _isRefused = true;
        }
        else if (saved.IsError)
        {
            _saveErrors[report.Report] = saved.FirstError.Type == ErrorType.Conflict
                ? saved.FirstError.Description
                : "The copy could not be saved. Try again.";
        }
        else
        {
            Toasts.Show("Copy Saved", report.Name + " saved.", NotifySeverity.Success);
            await RefreshAsync();
        }

        // The reload takes time, and another tournament may have been opened meanwhile.
        if (tournamentId != Id)
        {
            return;
        }

        _saving.Remove(report.Report);
        ShowChanges();
    }

    // Reads the list again without the skeleton, so the rows and the keyboard focus stay put.
    private async Task RefreshAsync()
    {
        var token = _work!.Token;
        var refresh = ++_refreshes;
        var reports = await Executor.ExecuteAsync("TournamentReports", "ListFinalsReports",
            ct => ReportsApi.ListFinalsReportsAsync(Id, ct), token);

        // A later save's answer is newer than this one.
        if (token.IsCancellationRequested || refresh != _refreshes)
        {
            return;
        }

        if (reports.IsError)
        {
            _reports = null;
            ShowError(reports.FirstError);
            return;
        }

        _reports = [.. reports.Value.Items.Select(report => report.ToViewModel())];
    }

    private static bool IsRefusal(Error error)
        => error.Type == ErrorType.Unauthorized || error.IsPermissionRefusal;

    private void ShowError(Error error)
    {
        _isRefused = IsRefusal(error);

        if (!_isRefused)
        {
            _errorMessage = error.Description;
        }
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