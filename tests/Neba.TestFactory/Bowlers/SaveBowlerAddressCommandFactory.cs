using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;

namespace Neba.TestFactory.Bowlers;

internal static class SaveBowlerAddressCommandFactory
{
    // The default token is a placeholder. Handler tests that unprotect for real must pass a protected one.
    public static SaveBowlerAddressCommand Create(
        BowlerId? bowlerId = null,
        uint? version = null,
        string? unit = null,
        bool? cannotBeVerified = null,
        string? matchToken = null,
        TypedBowlerAddress? typed = null)
        => new()
        {
            BowlerId = bowlerId ?? Neba.Api.Features.Bowlers.Domain.BowlerId.New(),
            Version = version ?? SaveBowlerAddressInputFactory.ValidVersion,
            Unit = unit,
            CannotBeVerified = cannotBeVerified ?? SaveBowlerAddressInputFactory.ValidCannotBeVerified,
            MatchToken = matchToken ?? (typed is null ? SaveBowlerAddressInputFactory.ValidMatchToken : null),
            Typed = typed
        };
}
