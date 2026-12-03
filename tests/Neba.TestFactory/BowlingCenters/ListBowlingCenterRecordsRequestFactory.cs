using Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

namespace Neba.TestFactory.BowlingCenters;

internal static class ListBowlingCenterRecordsRequestFactory
{
    public static ListBowlingCenterRecordsRequest Create(string? search = null, int? page = null, int? pageSize = null)
        => new()
        {
            Search = search,
            Page = page ?? ListBowlingCenterRecordsQueryFactory.ValidPage,
            PageSize = pageSize ?? ListBowlingCenterRecordsQueryFactory.ValidPageSize
        };
}
