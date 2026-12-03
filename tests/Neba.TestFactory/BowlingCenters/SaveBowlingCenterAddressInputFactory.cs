using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

namespace Neba.TestFactory.BowlingCenters;

public static class SaveBowlingCenterAddressInputFactory
{
    public const uint ValidVersion = 1234;
    public const string ValidMatchToken = "valid-match-token";

    public static SaveBowlingCenterAddressInput Create(uint? version = null, string? matchToken = null, string? unit = null)
        => new()
        {
            Version = version ?? ValidVersion,
            MatchToken = matchToken ?? ValidMatchToken,
            Unit = unit
        };
}
