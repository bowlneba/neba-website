using ErrorOr;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Tournaments.TournamentReports;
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

    [Inject] private ApiExecutor Executor { get; set; } = default!;

    [Inject] private ITournamentReportsApi ReportsApi { get; set; } = default!;

    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;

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

    private void ShowError(Error error)
    {
        _isRefused = error.Type == ErrorType.Unauthorized || error.IsPermissionRefusal;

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
