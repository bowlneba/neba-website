namespace Neba.Api.Contracts.Series.GetSeriesAdvancers;

/// <summary>The bowlers who advanced out of each settled tournament of a Series.</summary>
public sealed record SeriesAdvancersResponse
{
    /// <summary>The settled tournaments, in order. A tournament that is not settled is left out.</summary>
    public required IReadOnlyList<StageAdvancersResponse> Stages { get; init; }

    /// <summary>The Series Champion, or null until decided.</summary>
    public SeriesChampionResponse? Champion { get; init; }
}