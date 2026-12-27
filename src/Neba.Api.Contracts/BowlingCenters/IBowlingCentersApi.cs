
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Contracts.BowlingCenters.ListBowlingCenters;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

using Refit;

namespace Neba.Api.Contracts.BowlingCenters;

/// <summary>
/// Defines the bowling centers API contract.
/// </summary>
public interface IBowlingCentersApi
{
    /// <summary>
    /// Lists all bowling centers.
    /// </summary>
    /// <param name="cancellationToken">
    /// A token to cancel the operation.
    /// </param>
    /// <returns>
    /// A collection of bowling center summaries.
    /// </returns>
    [Get("/bowling-centers")]
    Task<IApiResponse<CollectionResponse<BowlingCenterSummaryResponse>>> ListBowlingCentersAsync(CancellationToken cancellationToken = default);

    /// <summary>Lists every bowling center for staff. Requires BowlingCenters.ViewCenters.</summary>
    [Get("/bowling-centers/records")]
    Task<IApiResponse<PaginationResponse<BowlingCenterRecordSummaryResponse>>> ListBowlingCenterRecordsAsync(
        string? search = null,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default);

    /// <summary>Gets one bowling center for staff. Requires BowlingCenters.ViewCenters.</summary>
    [Get("/bowling-centers/records/{certificationNumber}")]
    Task<IApiResponse<BowlingCenterRecordResponse>> GetBowlingCenterRecordAsync(
        string certificationNumber, CancellationToken cancellationToken = default);

    /// <summary>Saves a bowling center's address. Requires BowlingCenters.VerifyAddress.</summary>
    [Put("/bowling-centers/{certificationNumber}/address")]
    Task<IApiResponse> SaveBowlingCenterAddressAsync(
        string certificationNumber, SaveBowlingCenterAddressRequest request, CancellationToken cancellationToken = default);

    /// <summary>Replaces a bowling center's lanes. Requires BowlingCenters.EditLanes.</summary>
    [Put("/bowling-centers/{certificationNumber}/lanes")]
    Task<IApiResponse> SaveBowlingCenterLanesAsync(
        string certificationNumber, SaveBowlingCenterLanesRequest request, CancellationToken cancellationToken = default);
}
