namespace Neba.Api.Features.Stats.GetSeasonStats;

/// <summary>
/// Data transfer object representing the season's statistics, including individual bowler statistics, the
/// </summary>
public sealed record SeasonStatsDto
{
    /// <summary>
    /// Gets the season for which the statistics are being retrieved, representing the specific time period and context for the performance metrics and achievements included in the season's statistics. This property provides essential context for understanding the data and allows for accurate interpretation of the season's performance and achievements.
    /// </summary>
    public required SeasonWithStatsDto Season { get; init; }

    /// <summary>
    /// Gets a collection of seasons for which statistics are available, representing the range of time periods for which performance metrics and achievements have been recorded and can be retrieved. This collection provides insight into the historical context of the season's statistics and allows for comparison across different seasons, highlighting trends and changes in performance over time.
    /// </summary>
    public required IReadOnlyCollection<SeasonWithStatsDto> SeasonsWithStats { get; init; }

    /// <summary>
    /// Gets a collection of individual bowler season statistics, representing the performance metrics and achievements of each bowler throughout the season. This collection provides detailed insights into the performance of each participant, allowing for analysis and comparison of their achievements during the season's events.
    /// </summary>
    public required IReadOnlyCollection<BowlerSeasonStatsDto> BowlerStats { get; init; }

    /// <summary>
    /// Gets progressions for all six BOY race categories. Non-Open races are empty until Phase 2 prerequisites land.
    /// </summary>
    public required IReadOnlyDictionary<int, IReadOnlyCollection<BowlerOfTheYearPointsRaceSeriesDto>> BowlerOfTheYearRaces { get; init; }

    /// <summary>
    /// Gets a summary of the season's statistics, including total entries, total prize money, and other aggregated performance metrics. This summary provides a concise overview of the season's overall performance and key highlights, allowing for a quick assessment of the season's success and notable achievements.
    /// </summary>
    public required SeasonStatsSummaryDto Summary { get; init; }

    /// <summary>
    /// Gets how much of the season's prize money was paid as scholarship (SMART). Part of the total, not added to it.
    /// Not required, so an entry cached before it existed still reads.
    /// </summary>
    public decimal ScholarshipPrizeMoney { get; init; }

    /// <summary>
    /// Gets the minimum thresholds for a bowler's statistics to be included in the season's statistics, such as the minimum number of games, tournaments, and squads participated in. These thresholds ensure that the statistics reflect a meaningful level of participation and performance, allowing for accurate representation of the season's competitive landscape and ensuring that the data is relevant and significant for analysis and comparison.
    /// </summary>
    public required int MinimumNumberOfGames { get; init; }

    /// <summary>
    /// Gets the minimum number of tournaments a bowler must have participated in for their statistics to be included in the season's statistics. This threshold ensures that the statistics reflect a meaningful level of participation and performance across multiple events, allowing for accurate representation of the season's competitive landscape and ensuring that the data is relevant and significant for analysis and comparison.
    /// </summary>
    public required int MinimumNumberOfTournaments { get; init; }

    /// <summary>
    /// Gets the minimum number of entries a bowler must have for their statistics to be included in the season's statistics. This threshold ensures that the statistics reflect a meaningful level of participation and performance across multiple events, allowing for accurate representation of the season's competitive landscape and ensuring that the data is relevant and significant for analysis and comparison.
    /// </summary>
    public required int MinimumNumberOfEntries { get; init; }
}