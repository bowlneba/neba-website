namespace Neba.Api.Features.Series.Domain;

/// <summary>One submitted prize fund row.</summary>
public sealed record SeriesPrizeDefinition
{
    /// <summary>The Series Position.</summary>
    public required int Position { get; init; }

    /// <summary>The amount.</summary>
    public required decimal Amount { get; init; }
}
