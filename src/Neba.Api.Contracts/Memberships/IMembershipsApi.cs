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
}
