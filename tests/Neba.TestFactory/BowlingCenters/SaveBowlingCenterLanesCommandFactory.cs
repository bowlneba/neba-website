using Neba.Api.Features.BowlingCenters.SaveBowlingCenterLanes;

namespace Neba.TestFactory.BowlingCenters;

internal static class SaveBowlingCenterLanesCommandFactory
{
    public static SaveBowlingCenterLanesCommand Create(
        string? certificationNumber = null,
        uint? version = null,
        IReadOnlyCollection<SaveBowlingCenterLanesCommandRange>? ranges = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Version = version ?? SaveBowlingCenterLanesInputFactory.ValidVersion,
            Ranges = ranges ?? [SaveBowlingCenterLanesCommandRangeFactory.Create()]
        };
}
