namespace Neba.Api.Contracts.Tournaments.ListRegistrations;

/// <summary>Two lanes bowled as a pair.</summary>
public sealed record LanePairResponse
{
    /// <summary>The pair's first, odd lane. The other is the next one up.</summary>
    /// <example>1</example>
    public required int FirstLane { get; init; }

    /// <summary>The most bowlers the pair holds, or null when the center's size is not known.</summary>
    /// <example>5</example>
    public required int? MaxBowlers { get; init; }
}
