namespace Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;

/// <summary>A tax year's entry count, tournament by tournament.</summary>
public sealed record TaxPayEntryCountResponse
{
    /// <summary>The tax year.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>The entries of the tournaments that count.</summary>
    /// <example>640</example>
    public required int TotalEntries { get; init; }

    /// <summary>Whether no tournament keeps the count from being final.</summary>
    /// <example>true</example>
    public required bool IsFinal { get; init; }

    /// <summary>The tournaments ending in the year, earliest first.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<TaxPayTournamentEntryResponse> Tournaments { get; init; }
}
