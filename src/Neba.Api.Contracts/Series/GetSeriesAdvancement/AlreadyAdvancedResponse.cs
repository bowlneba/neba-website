namespace Neba.Api.Contracts.Series.GetSeriesAdvancement;

/// <summary>A bowler who finished inside a Qualifying tournament's cut but had already advanced from an earlier tournament.</summary>
public sealed record AlreadyAdvancedResponse
{
    /// <summary>The bowler id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIN</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler name.</summary>
    /// <example>Dave Smith</example>
    public required string BowlerName { get; init; }

    /// <summary>The place in the Series tournament.</summary>
    /// <example>3</example>
    public required int Place { get; init; }

    /// <summary>The earlier tournament the bowler advanced from.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIL</example>
    public required string EarlierStageId { get; init; }

    /// <summary>The earlier tournament's order.</summary>
    /// <example>1</example>
    public required int EarlierStageOrder { get; init; }
}