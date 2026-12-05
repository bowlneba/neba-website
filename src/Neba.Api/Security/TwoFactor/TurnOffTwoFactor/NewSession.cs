using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

/// <summary>A token pair that replaces the caller's, with the account it belongs to.</summary>
internal sealed record NewSession
{
    public required TokenPair Tokens { get; init; }

    public required Ulid UserId { get; init; }

    public required string Email { get; init; }
}
