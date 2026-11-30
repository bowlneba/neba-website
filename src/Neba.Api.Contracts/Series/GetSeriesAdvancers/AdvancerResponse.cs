namespace Neba.Api.Contracts.Series.GetSeriesAdvancers;

/// <summary>A bowler listed under a tournament. Most advanced; the Survivor standings, the Placement positions and the already-advanced rows also list those who did not.</summary>
public sealed record AdvancerResponse
{
    /// <summary>The bowler id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIN</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler name.</summary>
    /// <example>Dave Smith</example>
    public required string BowlerName { get; init; }

    /// <summary>The place in the Series tournament. Null for an added bowler, a Survivor tournament or a finalist until the Finale is Official.</summary>
    /// <example>3</example>
    public int? Place { get; init; }

    /// <summary>The block total of a Survivor tournament. Null otherwise.</summary>
    /// <example>1052</example>
    public int? BlockTotal { get; init; }

    /// <summary>True when the bowler advanced out of the tournament. False for a Survivor bowler who was cut, or a bowler who had already advanced.</summary>
    /// <example>true</example>
    public required bool Advanced { get; init; }

    /// <summary>The order of the earlier tournament the bowler already advanced from. Null otherwise.</summary>
    /// <example>1</example>
    public int? AlreadyAdvancedFromOrder { get; init; }

    /// <summary>The position on the Placement tournament, or the Finale finishing position once the Finale is Official. Null on other tournaments and for a finalist until then.</summary>
    /// <example>4</example>
    public int? Position { get; init; }

    /// <summary>True when a Placement bowler bowled the Series tournament. Null on other tournaments and for a finalist until the Finale is Official.</summary>
    /// <example>true</example>
    public bool? Bowled { get; init; }

    /// <summary>True when a Placement bowler made the Finale. Null when the Series has no Finale, or on other tournaments.</summary>
    /// <example>false</example>
    public bool? IsFinalist { get; init; }

    /// <summary>The saved payout. Null when none is saved or the finalist is still hidden.</summary>
    /// <example>175.00</example>
    public decimal? Amount { get; init; }
}