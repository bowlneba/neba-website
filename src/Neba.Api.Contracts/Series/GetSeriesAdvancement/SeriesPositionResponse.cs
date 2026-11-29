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
    public int? TournamentPlace { get; init; }

    /// <summary>The position the last compute gave. A finalist replacement does not change it.</summary>
    public required int ComputedPosition { get; init; }

    /// <summary>The entered Finale finishing position.</summary>
    public int? FinalePosition { get; init; }

    /// <summary>The step that pays this position: Placement or Finale.</summary>
    public required string SettledBy { get; init; }

    /// <summary>The prize amount for FinalePosition, else Position. Null when not set.</summary>
    public decimal? PrizeAmount { get; init; }

    /// <summary>The amount saved for this bowler.</summary>
    public decimal? PaidAmount { get; init; }
}