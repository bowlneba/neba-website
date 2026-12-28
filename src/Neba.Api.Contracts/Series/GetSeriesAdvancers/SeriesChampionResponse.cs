namespace Neba.Api.Contracts.Series.GetSeriesAdvancers;

/// <summary>The Series Champion.</summary>
public sealed record SeriesChampionResponse
{
    /// <summary>The bowler id.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1N</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler name.</summary>
    /// <example>Dave Smith</example>
    public required string BowlerName { get; init; }
}