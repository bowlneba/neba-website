using FastEndpoints;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordRequest
{
    [BindFrom("oilPatternId")]
    public string OilPatternId { get; set; } = string.Empty;
}
