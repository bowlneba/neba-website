using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

/// <summary>Asks for one bowling center, open or not, for staff. Not cached.</summary>
internal sealed record GetBowlingCenterRecordQuery
    : IQuery<ErrorOr<BowlingCenterRecordDto>>
{
    public required string CertificationNumber { get; init; }
}
