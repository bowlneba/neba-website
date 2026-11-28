namespace Neba.Api.Contracts.Series.GetSeriesAdvancers;

/// <summary>The prize amount for one Series Position.</summary>
public sealed record SeriesPrizeResponse
{
    /// <summary>The Series Position.</summary>
    /// <example>1</example>
    public required int Position { get; init; }

    /// <summary>The amount. Zero is valid.</summary>
    /// <example>1000.00</example>
    public required decimal Amount { get; init; }
}
