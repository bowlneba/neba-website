namespace Neba.Api.Contracts.TaxReporting.SetScholarships;

/// <summary>Marks or clears a bowler's tournament prizes as scholarship (SMART) money, all together.</summary>
public sealed record SetScholarshipsRequest
{
    /// <summary>The calendar year the tournaments ended.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The changes.</summary>
    /// <example>{ "marks": [ { "tournamentId": "01JSTX1234567890ABCDEFGHIJ", "isScholarship": true } ] }</example>
    public required SetScholarshipsInput Scholarships { get; init; }
}
