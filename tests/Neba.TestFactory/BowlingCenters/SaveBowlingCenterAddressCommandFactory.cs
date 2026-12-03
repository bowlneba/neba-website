using Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

namespace Neba.TestFactory.BowlingCenters;

internal static class SaveBowlingCenterAddressCommandFactory
{
    public static SaveBowlingCenterAddressCommand Create(
        string? certificationNumber = null,
        uint? version = null,
        string? matchToken = null,
        string? unit = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Version = version ?? SaveBowlingCenterAddressInputFactory.ValidVersion,
            MatchToken = matchToken ?? SaveBowlingCenterAddressInputFactory.ValidMatchToken,
            Unit = unit
        };
}
