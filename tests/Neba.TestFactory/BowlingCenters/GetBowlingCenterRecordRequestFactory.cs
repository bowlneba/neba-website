using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

namespace Neba.TestFactory.BowlingCenters;

internal static class GetBowlingCenterRecordRequestFactory
{
    public static GetBowlingCenterRecordRequest Create(string? certificationNumber = null)
        => new() { CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber };
}
