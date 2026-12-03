using FastEndpoints;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed class ListBowlingCenterRecordsRequest
{
    [BindFrom("search")]
    public string? Search { get; set; }

    [BindFrom("page")]
    public int Page { get; set; } = 1;

    [BindFrom("pageSize")]
    public int PageSize { get; set; } = 25;
}
