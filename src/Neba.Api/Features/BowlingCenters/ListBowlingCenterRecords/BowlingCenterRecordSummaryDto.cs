namespace Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;

internal sealed record BowlingCenterRecordSummaryDto
{
    public required string CertificationNumber { get; init; }

    public required string Name { get; init; }

    public required string City { get; init; }

    public required string Region { get; init; }

    public required string Status { get; init; }
}
