namespace Neba.Api.Contracts.Series.GetPrizeFund;

/// <summary>A saved payout.</summary>
public sealed record SavedPayoutResponse
{
    /// <summary>The payee.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIK</example>
    public required string BowlerId { get; init; }

    /// <summary>The payee's name.</summary>
    /// <example>Dave Smith</example>
    public required string BowlerName { get; init; }

    /// <summary>The amount.</summary>
    /// <example>200.00</example>
    public required decimal Amount { get; init; }
}
