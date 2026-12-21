using ErrorOr;

using Neba.Api.Contracts.Tournaments;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Detail;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// Loads the portal's tournament. Scoped, so the layout and the page it holds share one call to the API.
/// </summary>
internal sealed class PortalTournamentLoader(ApiExecutor apiExecutor, ITournamentsApi tournamentsApi)
{
    private string? _id;
    private Task<ErrorOr<PortalTournament>>? _load;

    /// <summary>
    /// The tournament, from memory when this request has loaded it or is loading it: the layout's page asks while the
    /// layout's own call is still out. The error is <see cref="ErrorType.NotFound"/> when there
    /// is no such tournament.
    /// </summary>
    public async Task<ErrorOr<PortalTournament>> GetAsync(string tournamentId, CancellationToken cancellationToken = default)
    {
        if (_load is { } load
            && string.Equals(_id, tournamentId, StringComparison.OrdinalIgnoreCase)
            && (!load.IsCompleted || (load.IsCompletedSuccessfully && !(await load).IsError)))
        {
            return await load;
        }

        return await LoadAsync(tournamentId, cancellationToken);
    }

    /// <summary>The tournament as it is now. For a circuit, which can outlive many changes to the tournament.</summary>
    public Task<ErrorOr<PortalTournament>> LoadAsync(string tournamentId, CancellationToken cancellationToken = default)
    {
        _id = tournamentId;
        _load = FetchAsync(tournamentId, cancellationToken);

        return _load;
    }

    private async Task<ErrorOr<PortalTournament>> FetchAsync(string tournamentId, CancellationToken cancellationToken)
    {
        var result = await apiExecutor.ExecuteAsync(
            "TournamentsApi",
            "GetTournamentDetail",
            ct => tournamentsApi.GetTournamentAsync(tournamentId, ct),
            cancellationToken);

        if (result.IsError)
        {
            // The API answers 400 to an ID that is not one, which is no different to the person from one that is not used.
            return result.FirstError.Type == ErrorType.Validation
                ? Error.NotFound(result.FirstError.Code, result.FirstError.Description)
                : result.FirstError;
        }

        return PortalTournament.From(result.Value.ToViewModel());
    }
}