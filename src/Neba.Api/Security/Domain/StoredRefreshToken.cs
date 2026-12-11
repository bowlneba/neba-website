using System.Diagnostics.CodeAnalysis;

using Methods = Neba.Api.Contracts.Security.AuthenticationMethods;

namespace Neba.Api.Security.Domain;

/// <summary>
/// The hashed refresh token record for a user: a small set of independently-valid slots plus the
/// time of the most recent successful redemption (drives absolute expiry).
/// </summary>
public sealed record StoredRefreshToken
{
    /// <summary>Gets the set of hashes currently acceptable for a refresh.</summary>
    public required IReadOnlyList<TokenSlot> Slots { get; init; }

    /// <summary>Gets the time of the most recent successful redemption.</summary>
    public required DateTimeOffset IssuedAt { get; init; }

    /// <summary>
    /// Gets how the session signed in. Set at sign-in and copied on every refresh. A record stored without it,
    /// or with null, reads as password only.
    /// </summary>
    [AllowNull]
    public IReadOnlyList<string> AuthenticationMethods
    {
        get;
        init => field = value ?? Methods.PasswordOnly;
    } = Methods.PasswordOnly;

    /// <summary>
    /// Gets when the session last accepted a two-factor code. Set by a correct code, copied on every refresh, never
    /// moved forward by anything else. A record stored without it reads as null, which is not recent.
    /// </summary>
    public DateTimeOffset? TwoFactorCodeAcceptedAt { get; init; }
}

/// <summary>
/// A single hashed refresh token that a refresh call may present.
/// </summary>
public sealed record TokenSlot
{
    /// <summary>Gets the hash of the refresh token this slot accepts.</summary>
    public required string Hash { get; init; }

    /// <summary>
    /// Gets the time at which this slot stops being accepted, or <see langword="null"/> if the slot
    /// is fully valid (not just a short-lived grace window after being superseded). A grace slot
    /// exists so a request that races in presenting a just-superseded hash - one already redeemed by
    /// someone else - isn't rejected outright; redeeming a grace slot reissues a one-time bridge
    /// token pair for that caller, but never persists a new slot, so a captured/replayed hash can't
    /// be redeemed repeatedly within the grace window to mint unlimited independently valid sessions.
    /// </summary>
    public DateTimeOffset? GracedUntil { get; init; }
}