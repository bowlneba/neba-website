namespace Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;

/// <summary>One tournament's part of a year's entry count.</summary>
public sealed record TaxPayTournamentEntryResponse
{
    /// <summary>The tournament's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string TournamentId { get; init; }

    /// <summary>The tournament's name.</summary>
    /// <example>NEBA Singles</example>
    public required string Name { get; init; }

    /// <summary>The day the tournament ended.</summary>
    /// <example>2026-06-14</example>
    public required DateOnly EndDate { get; init; }

    /// <summary>The tournament's type.</summary>
    /// <example>Singles</example>
    public required string Type { get; init; }

    /// <summary>Its entries, or null when a Baker has no count yet.</summary>
    /// <example>48</example>
    public int? Entries { get; init; }

    /// <summary>Where the count comes from (TaxPayEntrySourceValues).</summary>
    /// <example>squadScores</example>
    public required string Source { get; init; }

    /// <summary>Why the count is not final (TaxPayCountGapValues), or null.</summary>
    /// <example>noResults</example>
    public string? Gap { get; init; }
}
