using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

namespace Neba.TestFactory.Bowlers;

public static class SaveBowlerAddressInputFactory
{
    public const uint ValidVersion = 1234;
    public const bool ValidCannotBeVerified = false;
    public const string ValidMatchToken = "valid-match-token";

    // Exactly one of token and typed: passing typed drops the default token.
    public static SaveBowlerAddressInput Create(
        uint? version = null,
        string? unit = null,
        bool? cannotBeVerified = null,
        string? matchToken = null,
        TypedAddressInput? typed = null)
        => new()
        {
            Version = version ?? ValidVersion,
            Unit = unit,
            CannotBeVerified = cannotBeVerified ?? ValidCannotBeVerified,
            MatchToken = matchToken ?? (typed is null ? ValidMatchToken : null),
            Typed = typed
        };
}
