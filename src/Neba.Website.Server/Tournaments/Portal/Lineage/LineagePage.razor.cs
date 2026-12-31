using System.Globalization;

using ErrorOr;

using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.Tournaments.Lineage;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Tournaments.Portal.Lineage;

/// <summary>What NEBA owes the center for a tournament's games.</summary>
public sealed partial class LineagePage : ComponentBase, IDisposable
{
    private const string Api = "Lineage";

    private CancellationTokenSource? _work;
    private bool _isDisposed;
    private string? _openId;

    private PortalTournament? _tournament;
    private LineageResponse? _lineage;
    private string _rate = string.Empty;
    private string _donation = string.Empty;
    private string _finals = string.Empty;
    private bool _includeSquads;
    private string? _loadError;
    private string? _actionError;
    private string _actionErrorTitle = string.Empty;
    private bool _isRefused;
    private bool _isCancelled;
    private bool _isDirty;
    private bool _isSaving;
    private bool _isMaking;
    private bool _isWarning;

    [Inject] private ApiExecutor Executor { get; set; } = default!;

    [Inject] private ILineageApi LineageApi { get; set; } = default!;

    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;

    [Inject] private ToastService Toasts { get; set; } = default!;

    /// <summary>The tournament's ID, from the address.</summary>
    [Parameter]
    public string Id { get; set; } = string.Empty;

    private bool IsLoading => _lineage is null && _loadError is null && !_isRefused && !_isCancelled;

    private bool IsBusy => _isSaving || _isMaking;

    private string PrintLabel => _lineage is { IsFinal: true } ? "Print" : "Print estimate";

    private string? OfficialBlocked => true switch
    {
        _ when IsBusy => "Working...",
        _ when _isDirty => "Save the amounts before you print or make it official.",
        _ => LineageView.Blocked(_lineage!)
    };

    private string WarningText
        => LineageView.Why(_lineage!) + " The center may be paid this amount. If the games change, you will need "
            + "to make it official again.";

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

        (_tournament, _lineage, _loadError, _actionError) = (null, null, null, null);
        (_isRefused, _isCancelled, _isDirty, _isSaving, _isMaking, _isWarning) =
            (false, false, false, false, false, false);

        if (previous is not null)
        {
            await previous.CancelAsync();
            previous.Dispose();
        }

        var tournament = await TournamentLoader.LoadAsync(Id, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (tournament.IsError)
        {
            _loadError = tournament.FirstError.Description;
            return;
        }

        _tournament = tournament.Value;

        // The API refuses a cancelled tournament, so it is not asked.
        if (_tournament.Status == "Cancelled")
        {
            _isCancelled = true;
            return;
        }

        await ReadAsync(token);
    }

    private async Task ReadAsync(CancellationToken token)
    {
        var id = Id;
        var read = await Executor.ExecuteAsync(Api, "GetLineage",
            ct => LineageApi.GetLineageAsync(id, ct), token);

        if (_isDisposed || id != Id || token.IsCancellationRequested)
        {
            return;
        }

        if (read.IsError)
        {
            _lineage = null;
            _isRefused = IsRefusal(read.FirstError);
            _loadError = _isRefused ? null : read.FirstError.Description;
            return;
        }

        _lineage = read.Value;
        _rate = LineageView.Input(_lineage.LineageRate);
        _donation = LineageView.Input(_lineage.TrophyDonation);
        _finals = _lineage.TypedFinalsGames?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private void Edit(ref string field, ChangeEventArgs args)
    {
        field = args.Value?.ToString() ?? string.Empty;
        _isDirty = true;
        _actionError = null;
    }

    private async Task SaveAsync()
    {
        var finalsNumber = 0;
        var hasFinals = !string.IsNullOrWhiteSpace(_finals);

        if (!LineageView.TryAmount(_rate, out var rate)
            || !LineageView.TryAmount(_donation, out var donation)
            || (hasFinals && !int.TryParse(_finals, NumberStyles.None, CultureInfo.InvariantCulture, out finalsNumber)))
        {
            (_actionErrorTitle, _actionError) = ("Not Saved", "Enter numbers only.");
            return;
        }

        var id = Id;
        var request = new SetLineageAmountsRequest
        {
            TournamentId = id,
            Amounts = new()
            {
                LineageRate = rate,
                TrophyDonation = donation,
                // Hidden means the website works it out, so what was typed before is dropped.
                TypedFinalsGames = _lineage!.CanTypeFinalsGames && hasFinals ? finalsNumber : null
            }
        };

        _actionError = null;
        _isSaving = true;

        // Not the load's token: a save that has started runs to its end.
        var saved = await Executor.ExecuteAsync(Api, "SetLineageAmounts",
            ct => LineageApi.SetLineageAmountsAsync(id, request, ct), CancellationToken.None);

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
            Toasts.Show("Amounts Saved", "The lineage amounts were saved.", NotifySeverity.Success);
            await ReadAsync(_work!.Token);
        }

        _isSaving = false;
    }

    private Task StartOfficialAsync()
    {
        if (_lineage!.IsFinal)
        {
            return MakeAsync(acceptsProjected: false);
        }

        _isWarning = true;
        return Task.CompletedTask;
    }

    private async Task MakeAsync(bool acceptsProjected)
    {
        var id = Id;
        var request = new MakeLineageOfficialRequest
        {
            TournamentId = id,
            IncludeSquads = _includeSquads,
            AcceptsProjected = acceptsProjected
        };

        _actionError = null;
        _isMaking = true;
        var made = await Executor.ExecuteAsync(Api, "MakeLineageOfficial",
            ct => LineageApi.MakeLineageOfficialAsync(id, request, ct), CancellationToken.None);

        if (_isDisposed || id != Id)
        {
            return;
        }

        _isWarning = false;

        if (made.IsError)
        {
            ShowActionError("Not Made Official", made.FirstError, "The statement could not be made. Try again.");

            // The data may have changed since the page was read.
            if (!_isRefused && made.FirstError.Type == ErrorType.Conflict)
            {
                await ReadAsync(_work!.Token);
                _isWarning = !acceptsProjected && _lineage is { IsFinal: false };
            }
        }
        else
        {
            Toasts.Show("Statement Made Official", "The PDF is saved with the tournament's artifacts.",
                NotifySeverity.Success);
            await ReadAsync(_work!.Token);
        }

        _isMaking = false;
    }

    private static bool IsRefusal(Error error)
        => error.Type == ErrorType.Unauthorized || error.IsPermissionRefusal;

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
