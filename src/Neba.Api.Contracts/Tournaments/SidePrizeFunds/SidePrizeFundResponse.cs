namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>One side prize fund.</summary>
public sealed record SidePrizeFundResponse
{
    /// <summary>The fund's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGH2K</example>
    public required string Id { get; init; }

    /// <summary>The fund's name.</summary>
    /// <example>Youth Prize Fund</example>
    public required string Name { get; init; }

    /// <summary>The youngest a winner may be on the end date; null for no minimum.</summary>
    /// <example>50</example>
    public int? MinimumAge { get; init; }

    /// <summary>The oldest a winner may be on the start date; null for no maximum.</summary>
    /// <example>17</example>
    public int? MaximumAge { get; init; }

    /// <summary>The only gender that can win, "Male" or "Female"; null for any.</summary>
    /// <example>Female</example>
    public string? Gender { get; init; }

    /// <summary>What NEBA puts in; zero for nothing.</summary>
    /// <example>100</example>
    public required decimal NebaMoney { get; init; }

    /// <summary>All the fund's money.</summary>
    /// <example>600</example>
    public required decimal Total { get; init; }

    /// <summary>The sponsors' money, by sponsor name.</summary>
    public required IReadOnlyCollection<SidePrizeFundContributionResponse> Contributions { get; init; }

    /// <summary>What each place pays, by place.</summary>
    public required IReadOnlyCollection<SidePrizeFundPlaceResponse> Places { get; init; }

    /// <summary>The saved winners, by place.</summary>
    public required IReadOnlyCollection<SidePrizeFundWinnerResponse> Winners { get; init; }

    /// <summary>Winners the final standing suggests; empty until winners can be saved.</summary>
    public required IReadOnlyCollection<SidePrizeFundWinnerResponse> Suggestions { get; init; }

    /// <summary>Bowlers with a result who can win, by final standing.</summary>
    public required IReadOnlyCollection<SidePrizeFundBowlerResponse> Eligible { get; init; }

    /// <summary>Bowlers whose record cannot say whether they can win.</summary>
    public required IReadOnlyCollection<SidePrizeFundBowlerResponse> Undecided { get; init; }
}
