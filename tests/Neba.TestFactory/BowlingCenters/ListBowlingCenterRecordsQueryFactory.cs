using Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

namespace Neba.TestFactory.BowlingCenters;

internal static class ListBowlingCenterRecordsQueryFactory
{
    public const int ValidPage = 1;
    public const int ValidPageSize = 25;

    public static ListBowlingCenterRecordsQuery Create(string? search = null, int? page = null, int? pageSize = null)
        => new() { Search = search, Page = page ?? ValidPage, PageSize = pageSize ?? ValidPageSize };
}
