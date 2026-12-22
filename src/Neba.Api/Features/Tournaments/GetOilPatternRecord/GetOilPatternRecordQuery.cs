using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

/// <summary>Asks for one oil pattern and the tournaments using it, for staff. Not cached.</summary>
internal sealed record GetOilPatternRecordQuery
    : IQuery<ErrorOr<OilPatternRecordDto>>
{
    public required OilPatternId OilPatternId { get; init; }
}
