using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

/// <summary>Asks for one page of every bowling center, closed ones included, for staff. Not cached.</summary>
internal sealed record ListBowlingCenterRecordsQuery
    : IQuery<PagedResult<BowlingCenterRecordSummaryDto>>, IPaginationQuery
{
    public string? Search { get; init; }

    /// <inheritdoc />
    public required int Page { get; init; }

    /// <inheritdoc />
    public required int PageSize { get; init; }
}
