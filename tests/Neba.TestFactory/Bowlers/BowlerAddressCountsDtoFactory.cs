using Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

namespace Neba.TestFactory.Bowlers;

internal static class BowlerAddressCountsDtoFactory
{
    public const int ValidUnverified = 120;
    public const int ValidNoAddress = 40;
    public const int ValidCannotBeVerified = 3;
    public const int ValidNotSent = 2;
    public const int ValidVerified = 2500;

    public static BowlerAddressCountsDto Create(
        int? unverified = null,
        int? noAddress = null,
        int? cannotBeVerified = null,
        int? notSent = null,
        int? verified = null,
        int? all = null)
        => new()
        {
            Unverified = unverified ?? ValidUnverified,
            NoAddress = noAddress ?? ValidNoAddress,
            CannotBeVerified = cannotBeVerified ?? ValidCannotBeVerified,
            NotSent = notSent ?? ValidNotSent,
            Verified = verified ?? ValidVerified,
            All = all ?? ((unverified ?? ValidUnverified) + (noAddress ?? ValidNoAddress)
                + (cannotBeVerified ?? ValidCannotBeVerified) + (verified ?? ValidVerified))
        };
}
