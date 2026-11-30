namespace Neba.Api.Contracts.Series.GetSeriesAdvancers;

/// <summary>A bowler who advanced through the Bowler of the Year point list.</summary>
public sealed record PointsListBowlerResponse
{
    /// <summary>The bowler id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIN</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler name.</summary>
    /// <example>Pat Smith</example>
    public required string BowlerName { get; init; }

    /// <summary>The open-category Bowler of the Year points.</summary>
    /// <example>412</example>
    public required int Points { get; init; }
}