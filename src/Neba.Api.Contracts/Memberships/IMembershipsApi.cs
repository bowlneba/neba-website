using Neba.Api.Contracts.Memberships.GetFirstSeasonCounts;
using Neba.Api.Contracts.Memberships.GetMemberCounts;
using Neba.Api.Contracts.Memberships.ListMembershipYears;
using Neba.Api.Contracts.Memberships.ListNonRenewals;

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

    /// <summary>Lists one page of the members of the year before who have not renewed, most tournaments first.</summary>
    [Get("/membership-years/{year}/non-renewals")]
    Task<IApiResponse<PaginationResponse<NonRenewalResponse>>> ListNonRenewalsAsync(
        int year,
        int page = 1,
        int pageSize = 25,
        CancellationToken cancellationToken = default);

    /// <summary>Counts a year's new members, and how many of them bowled 2 or more tournaments.</summary>
    [Get("/membership-years/{year}/first-season-counts")]
    Task<IApiResponse<FirstSeasonCountsResponse>> GetFirstSeasonCountsAsync(
        int year,
        CancellationToken cancellationToken = default);
}
