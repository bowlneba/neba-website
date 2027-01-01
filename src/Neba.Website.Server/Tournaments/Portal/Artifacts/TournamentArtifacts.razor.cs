using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.ServiceDefaults.Time;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Tournaments.Portal.Artifacts;

/// <summary>One tournament's files.</summary>
[SuppressMessage("Naming", "CA1724:Type names should not match namespaces", Justification = "The page is named for its route. The contracts namespace holds the same resource.")]
public sealed partial class TournamentArtifacts : ComponentBase, IDisposable
{
    private const string ApiName = "TournamentArtifacts";

    private enum DialogKind { Upload, Edit, Delete }

    private sealed record OpenDialog(DialogKind Kind, TournamentArtifactResponse? Artifact);

    private CancellationTokenSource? _work;
    private bool _isDisposed;

    private IReadOnlyList<TournamentArtifactResponse>? _artifacts;
    private IReadOnlyList<PortalSquad> _squads = [];

    // The API's own spelling of the ID, for the file links.
    private string _tournamentId = string.Empty;
    private string? _openId;
    private bool _hasFailed;
    private OpenDialog? _dialog;

    private bool _mayUpload;
    private bool _mayEdit;
    private bool _mayDelete;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private ITournamentArtifactsApi ArtifactsApi { get; set; } = default!;
    [Inject] private ITournamentsApi TournamentsApi { get; set; } = default!;
    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;

    [CascadingParameter] private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The tournament's ID, from the address.</summary>
    [Parameter]
    public string Id { get; set; } = string.Empty;

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks", Justification = "The cascading authentication state is the Blazor way to read the user.")]
    protected override async Task OnInitializedAsync()
    {
        _openId = Id;
        var user = (await AuthenticationState).User;
        _mayUpload = user.HasAnyPermission([Permissions.UploadTournamentArtifacts]);
        _mayEdit = user.HasAnyPermission([Permissions.EditTournamentArtifacts]);
        _mayDelete = user.HasAnyPermission([Permissions.DeleteTournamentArtifacts]);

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
        _artifacts = null;
        _squads = [];
        _dialog = null;

        return LoadAsync();
    }

    private PortalSquad? SquadOf(TournamentArtifactResponse artifact)
        => _squads.FirstOrDefault(squad => squad.Id == artifact.SquadId);

    private static string Detail(TournamentArtifactResponse artifact)
        => $"{artifact.Category}. {ArtifactText.TypeAndSize(artifact)}. Added {NebaTime.ToEastern(artifact.AddedAtUtc):MMM d, yyyy}"
            + (artifact.AddedBy is null ? "." : $" by {artifact.AddedBy}.");

    private static string DeleteMessage(TournamentArtifactResponse artifact)
        => "\"" + artifact.Name + "\" and its file are removed. This cannot be undone.";

    private async Task LoadAsync()
    {
        var token = RestartWork();
        _hasFailed = false;
        ShowChanges();

        var tournamentTask = TournamentLoader.LoadAsync(Id, token);
        var squadsTask = Executor.ExecuteAsync("Tournaments", "ListSquads", ct => TournamentsApi.ListSquadsAsync(Id, ct), token);
        var artifactsTask = Executor.ExecuteAsync(ApiName, "ListTournamentArtifacts", ct => ArtifactsApi.ListTournamentArtifactsAsync(Id, ct), token);
        await Task.WhenAll(tournamentTask, squadsTask, artifactsTask);

        var tournament = await tournamentTask;
        var squads = await squadsTask;
        var artifacts = await artifactsTask;

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (tournament.IsError || squads.IsError || artifacts.IsError)
        {
            _artifacts = null;
            _hasFailed = true;
            ShowChanges();
            return;
        }

        _tournamentId = tournament.Value.Id;
        _squads = PortalSquad.ListFrom(squads.Value.Items);
        _artifacts = [.. artifacts.Value.Items];
        ShowChanges();
    }

    private void Open(DialogKind kind, TournamentArtifactResponse? artifact = null) => _dialog = new(kind, artifact);

    private void CloseDialog() => _dialog = null;

    private Task ReloadAsync()
    {
        CloseDialog();
        return LoadAsync();
    }

    private async Task<ErrorOr<Success>> AddAsync(ArtifactFormEntry entry)
    {
        var request = new AddTournamentArtifactRequest { TournamentId = Id, Artifact = entry.Artifact, File = entry.File! };
        var added = await Executor.ExecuteAsync(ApiName, "AddTournamentArtifact",
            ct => ArtifactsApi.AddTournamentArtifactAsync(Id, request, ct), CancellationToken.None);

        return added.IsError ? added.Errors : await FinishAsync("File Uploaded", entry.Artifact.Name + " added.");
    }

    private async Task<ErrorOr<Success>> EditAsync(TournamentArtifactResponse artifact, ArtifactFormEntry entry)
    {
        var request = new EditTournamentArtifactRequest { TournamentId = Id, ArtifactId = artifact.Id, Artifact = entry.Artifact };
        var edited = await Executor.ExecuteAsync(ApiName, "EditTournamentArtifact",
            ct => ArtifactsApi.EditTournamentArtifactAsync(Id, artifact.Id, request, ct), CancellationToken.None);

        return edited.IsError ? edited : await FinishAsync("Artifact Changed", "Changes saved.");
    }

    private async Task<ErrorOr<Success>> DeleteAsync(TournamentArtifactResponse artifact)
    {
        var deleted = await Executor.ExecuteAsync(ApiName, "DeleteTournamentArtifact",
            ct => ArtifactsApi.DeleteTournamentArtifactAsync(Id, artifact.Id, ct), CancellationToken.None);

        return deleted.IsError ? deleted : await FinishAsync("Artifact Deleted", artifact.Name + " deleted.");
    }

    private async Task<ErrorOr<Success>> FinishAsync(string title, string message)
    {
        _dialog = null;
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