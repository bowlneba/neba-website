namespace Neba.Api.Contracts.Series.GetSeriesAdvancers;

/// <summary>The bowlers who advanced out of each settled tournament of a Series.</summary>
public sealed record SeriesAdvancersResponse
{
    /// <summary>The settled tournaments, in order. A tournament that is not settled is left out.</summary>
    public required IReadOnlyList<StageAdvancersResponse> Stages { get; init; }

    /// <summary>The Bowler of the Year point list, which sits between the Qualifying and Survivor tournaments. Null until Official.</summary>
    public SeriesPointsListResponse? PointsList { get; init; }

    /// <summary>The Series Champion, or null until decided.</summary>
    public SeriesChampionResponse? Champion { get; init; }

    /// <summary>The prize fund not yet paid, by position. Empty when there is nothing to show. A position left out has no amount yet.</summary>
    public required IReadOnlyList<SeriesPrizeResponse> PrizeFund { get; init; }
}