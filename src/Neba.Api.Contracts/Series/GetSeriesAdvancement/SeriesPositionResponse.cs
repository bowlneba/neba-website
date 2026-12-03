namespace Neba.Api.Contracts.Series.GetSeriesAdvancement;

/// <summary>A bowler's position in the Placement Round.</summary>
public sealed record SeriesPositionResponse
{
    /// <summary>The bowler id.</summary>
    public required string BowlerId { get; init; }

    /// <summary>The bowler name.</summary>
    public required string BowlerName { get; init; }

    /// <summary>The position.</summary>
    public required int Position { get; init; }

    /// <summary>True when the bowler bowled.</summary>
    public required bool Bowled { get; init; }

    /// <summary>True when the bowler is a finalist. Null when not known.</summary>
    public bool? IsFinalist { get; init; }

    /// <summary>The place the bowler finished in the Series tournament. Null when unplaced.</summary>
    /// <example>2</example>
    public int? TournamentPlace { get; init; }

    /// <summary>The position the last compute gave. A finalist replacement does not change it.</summary>
    /// <example>5</example>
    public required int ComputedPosition { get; init; }

    /// <summary>The entered Finale finishing position.</summary>
    /// <example>1</example>
    public int? FinalePosition { get; init; }

    /// <summary>The step that pays this position: Placement or Finale.</summary>
    /// <example>Placement</example>
    public required string SettledBy { get; init; }

    /// <summary>The prize amount for FinalePosition, else Position. Null when not set.</summary>
    /// <example>200.00</example>
    public decimal? PrizeAmount { get; init; }

    /// <summary>The amount saved for this bowler.</summary>
    /// <example>175.00</example>
    public decimal? PaidAmount { get; init; }

    /// <summary>False when the bowler cannot be picked as a replacement finalist.</summary>
    /// <example>true</example>
    public required bool CanBeChosen { get; init; }
}