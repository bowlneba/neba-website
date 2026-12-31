using Refit;

namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>A tournament's prize list, for staff.</summary>
public interface IPrizeListApi
{
    /// <summary>Gets the prize list.</summary>
    [Get("/tournaments/{tournamentId}/prize-list")]
    Task<IApiResponse<PrizeListResponse>> GetPrizeListAsync(string tournamentId, CancellationToken cancellationToken = default);

    /// <summary>Saves the side prizes and changed place ticks.</summary>
    [Put("/tournaments/{tournamentId}/prize-list")]
    Task<IApiResponse> SavePrizeListAsync(
        string tournamentId, [Body] SavePrizeListRequest request, CancellationToken cancellationToken = default);

    /// <summary>Makes the public list and the USBC copy from what is saved.</summary>
    [Put("/tournaments/{tournamentId}/prize-list/saved-copies")]
    Task<IApiResponse<MadePrizeListResponse>> MakePrizeListAsync(string tournamentId, CancellationToken cancellationToken = default);
}
