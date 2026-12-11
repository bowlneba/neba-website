using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Memberships.ListNonRenewals;

/// <summary>A bowler who has not renewed.</summary>
public sealed record NonRenewalResponse
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHJK</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name, last name first.</summary>
    /// <example>Pell, Marcus</example>
    [PersonalData]
    public required string BowlerName { get; init; }

    /// <summary>Tournaments bowled in the prior year's season.</summary>
    /// <example>7</example>
    public required int Tournaments { get; init; }
}
