using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

namespace Neba.TestFactory.BowlingCenters;

public static class SaveBowlingCenterAddressRequestFactory
{
    public static SaveBowlingCenterAddressRequest Create(
        string? certificationNumber = null,
        SaveBowlingCenterAddressInput? address = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Address = address ?? SaveBowlingCenterAddressInputFactory.Create()
        };
}
