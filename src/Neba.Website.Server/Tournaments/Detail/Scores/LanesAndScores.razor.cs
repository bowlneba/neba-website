using System.Globalization;

using Microsoft.AspNetCore.Components;
using Microsoft.FeatureManagement;

using Neba.Api.Contracts.Tournaments;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Tournaments.Detail.Scores;

/// <summary>A tournament page's lane assignments or results, its squad scores, and the switch between them.</summary>
public sealed partial class LanesAndScores : ComponentBase, IDisposable
{
    private const string FirstView = "first";
    private const string ScoresView = "scores";

    private readonly CancellationTokenSource _disposed = new();
    private SquadScoresViewModel? _scores;
    private bool _failed;
    private bool _loading;
    private bool _scoresOpened;

    [Inject] private ApiExecutor ApiExecutor { get; set; } = default!;
    [Inject] private ITournamentsApi TournamentsApi { get; set; } = default!;
    [Inject] private IFeatureManager FeatureManager { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    /// <summary>The tournament's ID.</summary>
    [Parameter, EditorRequired] public string TournamentId { get; set; } = string.Empty;

    /// <summary>The tournament's type, by name. Each type has its own flag.</summary>
    [Parameter, EditorRequired] public string TournamentType { get; set; } = string.Empty;

    /// <summary>Whether the tournament has yet to finish.</summary>
    [Parameter, EditorRequired] public bool IsScheduled { get; set; }

    /// <summary>The squad named in the page's address, if any.</summary>
    [Parameter] public string? SquadId { get; set; }

    /// <summary>Whether the tournament has results to show.</summary>
    [Parameter] public bool HasResults { get; set; }

    /// <summary>The results section, shown first once the tournament has finished.</summary>
    [Parameter] public RenderFragment? Results { get; set; }

    /// <summary>The side prize funds whose winners are in, each with its own view.</summary>
    [Parameter] public IReadOnlyList<SidePrizeFundViewModel> Funds { get; set; } = [];

    private bool HasScores => _scores is { HasScores: true };

    private bool HasSwitch => (IsScheduled || HasResults) && (HasScores || Funds.Count > 0);

    // Lane assignments or results first, unless the address names a squad and there are scores to show for it.
    private string View
    {
        get => field ?? (SquadId is not null && (_loading || HasScores) ? ScoresView : FirstView);
        set;
    }

    private bool ShowingScores => View == ScoresView;

    private bool ShowingFirst => View == FirstView;

    // The list is long and the page opens without it, so it is built only once someone looks. It then stays, to keep
    // "Show all" as they left it.
    private bool RendersScores => !HasSwitch || ShowingScores || _scoresOpened;

    // "Senior / Women" reads SquadScores_SeniorWomen.
    private static string FlagFor(string tournamentType)
        => "SquadScores_" + string.Concat(tournamentType.Where(char.IsAsciiLetterOrDigit));

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        if (!await FeatureManager.IsEnabledAsync(FlagFor(TournamentType)))
        {
            return;
        }

        _loading = true;
        var result = await ApiExecutor.ExecuteAsync(
            "TournamentsApi",
            "ListSquadScores",
            ct => TournamentsApi.ListSquadScoresAsync(TournamentId, ct),
            _disposed.Token);

        _loading = false;
        _failed = result.IsError;
        if (!result.IsError)
        {
            _scores = result.Value.ToViewModel();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _disposed.Cancel();
        _disposed.Dispose();
    }

    private static string FundView(int index) => "fund-" + index.ToString(CultureInfo.InvariantCulture);

    private string Pressed(string view) => View == view ? "true" : "false";

    private void Show(string view)
    {
        _scoresOpened |= ShowingScores;
        View = view;
    }

    private void ShowFirst() => Show(FirstView);

    private void ShowScores() => Show(ScoresView);

    private void SelectSquad(string squadId)
    {
        Show(ScoresView);
        Navigation.NavigateTo(Navigation.GetUriWithQueryParameter("squad", squadId), replace: true);
    }
}