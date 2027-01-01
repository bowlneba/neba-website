using Refit;

namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>A tournament's side prize funds, for staff.</summary>
public interface ISidePrizeFundsApi
{
    /// <summary>Gets the funds, their winners and who can win.</summary>
    [Get("/tournaments/{tournamentId}/side-prize-funds")]
    Task<IApiResponse<SidePrizeFundsResponse>> ListAsync(string tournamentId, CancellationToken cancellationToken = default);

    /// <summary>Adds a fund.</summary>
    [Post("/tournaments/{tournamentId}/side-prize-funds")]
    Task<IApiResponse<CreatedSidePrizeFundResponse>> CreateAsync(
        string tournamentId, [Body] CreateSidePrizeFundRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changes a fund.</summary>
    [Put("/tournaments/{tournamentId}/side-prize-funds/{fundId}")]
    Task<IApiResponse> EditAsync(
        string tournamentId, string fundId, [Body] EditSidePrizeFundRequest request, CancellationToken cancellationToken = default);

    /// <summary>Removes a fund and its winners.</summary>
    [Delete("/tournaments/{tournamentId}/side-prize-funds/{fundId}")]
    Task<IApiResponse> DeleteAsync(string tournamentId, string fundId, CancellationToken cancellationToken = default);

    /// <summary>Saves a fund's winners.</summary>
    [Put("/tournaments/{tournamentId}/side-prize-funds/{fundId}/winners")]
    Task<IApiResponse> SaveWinnersAsync(
        string tournamentId, string fundId, [Body] SaveSidePrizeFundWinnersRequest request,
        CancellationToken cancellationToken = default);
}
