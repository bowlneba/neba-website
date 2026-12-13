namespace Neba.Api.Contracts.TaxReporting.VerifyTinManually;

/// <summary>Verifies a failed name and SSN pair by hand.</summary>
public sealed record VerifyTinManuallyRequest
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The verification.</summary>
    /// <example>{ "reason": "Checked against a signed W-9.", "version": 1234 }</example>
    public required VerifyTinManuallyInput Verification { get; init; }
}
