using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

namespace Neba.TestFactory.BowlingCenters;

internal static class GetBowlingCenterRecordQueryFactory
{
    public static GetBowlingCenterRecordQuery Create(string? certificationNumber = null)
        => new() { CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber };
}
