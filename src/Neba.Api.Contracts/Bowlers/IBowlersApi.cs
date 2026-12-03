using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Contracts.Bowlers.GetBowlerTitles;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Contracts.Bowlers.SearchBowlers;

using Refit;

namespace Neba.Api.Contracts.Bowlers;

/// <summary>
/// Defines the bowlers API contract.
/// </summary>
public interface IBowlersApi
{
    /// <summary>
    /// Retrieves the titles won by a specific bowler, including details about each tournament.
    /// </summary>
    /// <param name="bowlerId">The unique identifier of the bowler.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A response containing the bowler's titles.</returns>
    [Get("/bowlers/{bowlerId}/titles")]
    Task<IApiResponse<BowlerTitlesResponse>> GetBowlerTitlesAsync(string bowlerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches bowlers by name. Needs at least 3 characters and returns at most 20 bowlers.
    /// </summary>
    /// <param name="name">Part of the bowler's name.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The matching bowlers, ordered by last then first name.</returns>
    [Get("/bowlers")]
    Task<IApiResponse<CollectionResponse<BowlerSearchResponse>>> SearchBowlersAsync(
        string name,
        CancellationToken cancellationToken = default);

    /// <summary>Lists living bowlers by address state. Requires Bowlers.ViewAddresses.</summary>
    [Get("/bowlers/addresses")]
    Task<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>> ListBowlerAddressesAsync(
        string? filter = null,
        string? search = null,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default);

    /// <summary>Counts living bowlers by address state. Requires Bowlers.ViewAddresses.</summary>
    [Get("/bowlers/addresses/counts")]
    Task<IApiResponse<BowlerAddressCountsResponse>> GetBowlerAddressCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets one living bowler's address. Requires Bowlers.ViewAddresses.</summary>
    [Get("/bowlers/{bowlerId}/address")]
    Task<IApiResponse<BowlerAddressResponse>> GetBowlerAddressAsync(string bowlerId, CancellationToken cancellationToken = default);

    /// <summary>Saves a bowler's address. Requires Bowlers.VerifyAddresses.</summary>
    [Put("/bowlers/{bowlerId}/address")]
    Task<IApiResponse> SaveBowlerAddressAsync(string bowlerId, SaveBowlerAddressRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sends a bowler's address to the management software again. Requires Bowlers.VerifyAddresses.</summary>
    [Post("/bowlers/{bowlerId}/address/software-sends")]
    Task<IApiResponse> ResendBowlerAddressAsync(string bowlerId, CancellationToken cancellationToken = default);
}
