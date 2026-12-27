using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

namespace Neba.TestFactory.BowlingCenters;

public static class SaveBowlingCenterLanesRequestFactory
{
    public static SaveBowlingCenterLanesRequest Create(
        string? certificationNumber = null, SaveBowlingCenterLanesInput? lanes = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Lanes = lanes ?? SaveBowlingCenterLanesInputFactory.Create()
        };
}
