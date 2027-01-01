using System.Globalization;

using ErrorOr;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.ServiceDefaults.Time;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Tournaments.Portal.PrizeList;

/// <summary>A tournament's side prizes, and the list of every prize paid.</summary>
public sealed partial class PrizeListPage : ComponentBase, IDisposable
{
    private const string Api = "PrizeList";

    private readonly PrizeListFocus _focus = new();
    private Dictionary<string, string> _problems = [with(StringComparer.Ordinal)];
    private CancellationTokenSource? _work;
    private bool _isDisposed;
    private string? _openId;

    // The API's own spelling of the ID, for the file links.
    private string _tournamentId = string.Empty;
    private string _closedReason = string.Empty;
    private PrizeListForm? _form;
    private string? _loadError;
    private string? _actionError;
    private string _actionErrorTitle = string.Empty;
    private bool _isRefused;
    private bool _isDirty;
    private bool _isSaving;
    private bool _isMaking;

    [Inject] private ApiExecutor Executor { get; set; } = default!;

    [Inject] private IPrizeListApi PrizeListApi { get; set; } = default!;

    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;

    [Inject] private ToastService Toasts { get; set; } = default!;

    /// <summary>The tournament's ID, from the address.</summary>
    [Parameter]
    public string Id { get; set; } = string.Empty;

    private bool IsLoading => _form is null && _loadError is null && !_isRefused;

    private bool IsBusy => _isSaving || _isMaking;

    private bool CanSave => !IsBusy && _form is not null && (_isDirty || _form.Response.SavedAtUtc is null);

    private string? MakeBlocked => true switch
    {
        _ when IsBusy => "Working...",
        _ when _isDirty || _form?.Response.SavedAtUtc is null => "Save before making the list.",
        _ => null
    };

    private string SavedText
        => _form?.Response.SavedAtUtc is { } saved
            ? "Saved " + NebaTime.ToEastern(saved).ToString("MMMM d 'at' h:mm tt", CultureInfo.InvariantCulture) + "."
            : "Not saved yet. These are suggestions from the scores.";

    private static string ClosedReasonFor(string status) => status switch
    {
        "Cancelled" => "This tournament was cancelled, so no prizes can be entered.",
        "Completed" or "Truncated"
            => "Prizes can be entered once this tournament's results arrive from the management software.",
        _ => "Prizes can be entered once the tournament is completed and its results have arrived from the management software."
    };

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
        var previous = _work;
        _work = new CancellationTokenSource();
        var token = _work.Token;

        _form = null;
        _loadError = null;
        _actionError = null;
        _isRefused = false;
        _isDirty = false;
        _isSaving = false;
        _isMaking = false;
        _problems.Clear();
        _focus.Pending = null;

        if (previous is not null)
        {
            await previous.CancelAsync();
            previous.Dispose();
        }

        var tournamentTask = TournamentLoader.LoadAsync(Id, token);
        var listTask = Executor.ExecuteAsync(Api, "GetPrizeList",
            ct => PrizeListApi.GetPrizeListAsync(Id, ct), token);
        await Task.WhenAll(tournamentTask, listTask);

        var tournament = await tournamentTask;
        var list = await listTask;

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (tournament.IsError)
        {
            _loadError = tournament.FirstError.Description;
        }
        else if (list.IsError)
        {
            ShowLoadError(list.FirstError);
        }
        else
        {
            _tournamentId = tournament.Value.Id;
            _closedReason = ClosedReasonFor(tournament.Value.Status);
            _form = PrizeListForm.From(list.Value);
        }
    }

    // Reads again without the skeleton, so the page stays where it is.
    private async Task ReloadAsync()
    {
        var id = Id;
        var list = await Executor.ExecuteAsync(Api, "GetPrizeList",
            ct => PrizeListApi.GetPrizeListAsync(id, ct), _work!.Token);

        if (_isDisposed || id != Id)
        {
            return;
        }

        if (list.IsError)
        {
            _form = null;
            ShowLoadError(list.FirstError);
            return;
        }

        _form = PrizeListForm.From(list.Value);
    }

    private void Changed()
    {
        _isDirty = true;
        _actionError = null;

        // Clears messages as they are fixed; adds none before the next Save.
        if (_problems.Count > 0)
        {
            var left = _form!.Check().Select(problem => problem.FieldId).ToHashSet(StringComparer.Ordinal);
            _problems = _problems.Where(p => left.Contains(p.Key))
                .ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
        }
    }

    private async Task SaveAsync()
    {
        var problems = _form!.Check();
        _problems = problems.GroupBy(p => p.FieldId, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Message, StringComparer.Ordinal);
        _actionError = null;

        if (problems.Count > 0)
        {
            _focus.Pending = problems[0].FieldId;
            return;
        }

        var id = Id;
        var request = _form.ToRequest(id);
        _isSaving = true;

        // Not the load's token: a save that has started runs to its end.
        var saved = await Executor.ExecuteAsync(Api, "SavePrizeList",
            ct => PrizeListApi.SavePrizeListAsync(id, request, ct), CancellationToken.None);

        if (_isDisposed || id != Id)
        {
            return;
        }

        if (saved.IsError)
        {
            ShowActionError("Not Saved", saved.FirstError, "Not saved. Try again.");
        }
        else
        {
            // Cleared before the reload, so a failed reload does not ask to discard saved work.
            _isDirty = false;
            Toasts.Show("Prize List Saved", "The prize list was saved.", NotifySeverity.Success);
            await ReloadAsync();
        }

        _isSaving = false;
    }

    private async Task MakeAsync()
    {
        var id = Id;
        _actionError = null;
        _isMaking = true;

        var made = await Executor.ExecuteAsync(Api, "MakePrizeList",
            ct => PrizeListApi.MakePrizeListAsync(id, ct), CancellationToken.None);

        if (_isDisposed || id != Id)
        {
            return;
        }

        if (made.IsError)
        {
            ShowActionError("List Not Made", made.FirstError, "The list could not be made. The last copy is kept.");
        }
        else
        {
            Toasts.Show("Prize List Made", "Both copies were saved.", NotifySeverity.Success);

            // Making changes only the copies, so the list is not read again. The form stays as it is.
            _form!.SetCopies(made.Value.Public, made.Value.Usbc);
        }

        _isMaking = false;
    }

    private static bool IsRefusal(Error error)
        => error.Type == ErrorType.Unauthorized || error.IsPermissionRefusal;

    private void ShowLoadError(Error error)
    {
        _isRefused = IsRefusal(error);

        if (!_isRefused)
        {
            _loadError = error.Description;
        }
    }

    private void ShowActionError(string title, Error error, string fallback)
    {
        if (IsRefusal(error))
        {
            _isRefused = true;
            _isDirty = false;
            return;
        }

        _actionErrorTitle = title;
        _actionError = error.Type is ErrorType.Conflict or ErrorType.Validation ? error.Description : fallback;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        _work?.Cancel();
        _work?.Dispose();
        _work = null;
    }
}