using FastEndpoints;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordRequest
{
    [BindFrom("certificationNumber")]
    public string CertificationNumber { get; set; } = string.Empty;
}
