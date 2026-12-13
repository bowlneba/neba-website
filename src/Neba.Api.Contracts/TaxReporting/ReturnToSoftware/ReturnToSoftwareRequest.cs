namespace Neba.Api.Contracts.TaxReporting.ReturnToSoftware;

/// <summary>Gives a bowler back to the Software.</summary>
public sealed record ReturnToSoftwareRequest
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The new owner.</summary>
    /// <example>{ "owner": "Software", "reason": "Wrong bowler verified", "version": 1234 }</example>
    public required ReturnToSoftwareInput NameOwner { get; init; }
}
