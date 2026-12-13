namespace Neba.Api.Contracts.TaxReporting.ChangeLegalName;

/// <summary>Changes a verified bowler's legal name.</summary>
public sealed record ChangeLegalNameRequest
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The new legal name.</summary>
    /// <example>{ "firstName": "Marcus", "lastName": "Pell", "reason": "Married", "version": 1234 }</example>
    public required ChangeLegalNameInput LegalName { get; init; }
}
