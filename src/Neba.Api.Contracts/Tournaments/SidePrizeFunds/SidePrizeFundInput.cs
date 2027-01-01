namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>What staff enter for a side prize fund.</summary>
public sealed record SidePrizeFundInput
{
    /// <summary>The fund's name.</summary>
    /// <example>Youth Prize Fund</example>
    public required string Name { get; init; }

    /// <summary>The youngest a winner may be on the end date; null for no minimum.</summary>
    /// <example>50</example>
    public required int? MinimumAge { get; init; }

    /// <summary>The oldest a winner may be on the start date; null for no maximum.</summary>
    /// <example>17</example>
    public required int? MaximumAge { get; init; }

    /// <summary>The only gender that can win, "M" or "F"; null for any.</summary>
    /// <example>F</example>
    public required string? Gender { get; init; }

    /// <summary>What NEBA puts in; zero for nothing.</summary>
    /// <example>100</example>
    public required decimal NebaMoney { get; init; }

    /// <summary>The sponsors' money, one line for each sponsor.</summary>
    public required IReadOnlyCollection<SidePrizeFundContributionInput> Contributions { get; init; }

    /// <summary>What each place pays. They add up to the fund's money.</summary>
    public required IReadOnlyCollection<SidePrizeFundPlaceInput> Places { get; init; }
}
