using Neba.Api.Contracts.Memberships.GetMemberCounts;
using Neba.Api.Contracts.Memberships.ListMembershipYears;

using Refit;

namespace Neba.Api.Contracts.Memberships;

/// <summary>The membership dashboard API. Every method requires Memberships.View.</summary>
public interface IMembershipsApi
{
    /// <summary>Lists the membership years staff can pick, newest first.</summary>
    [Get("/membership-years")]
    Task<IApiResponse<CollectionResponse<MembershipYearResponse>>> ListMembershipYearsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Counts a year's members by month and state, leaving out the types in <paramref name="excludeType"/>.</summary>
    [Get("/membership-years/{year}/member-counts")]
    Task<IApiResponse<MemberCountsResponse>> GetMemberCountsAsync(
        int year,
        [Query(CollectionFormat.Multi)] IEnumerable<string>? excludeType = null,
        CancellationToken cancellationToken = default);
}
