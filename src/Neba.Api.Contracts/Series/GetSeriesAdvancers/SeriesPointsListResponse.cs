namespace Neba.Api.Contracts.Series.GetSeriesAdvancers;

/// <summary>The Official Bowler of the Year point list.</summary>
public sealed record SeriesPointsListResponse
{
    /// <summary>The date the points were taken.</summary>
    /// <example>2026-05-17</example>
    public required DateOnly AsOf { get; init; }

    /// <summary>The bowlers who advanced on points, highest first. Empty when there were no vacancies.</summary>
    public required IReadOnlyList<PointsListBowlerResponse> Bowlers { get; init; }
}