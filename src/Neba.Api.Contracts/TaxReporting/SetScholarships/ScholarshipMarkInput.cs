namespace Neba.Api.Contracts.TaxReporting.SetScholarships;

/// <summary>Whether one tournament prize is scholarship money.</summary>
public sealed record ScholarshipMarkInput
{
    /// <summary>The tournament's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string TournamentId { get; init; }

    /// <summary>True to mark the prize as scholarship, false to count it as earnings again.</summary>
    /// <example>true</example>
    public required bool IsScholarship { get; init; }
}
