using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A bowler who won from a side prize fund.</summary>
public sealed class SidePrizeFundWinner
{
    /// <summary>The row's ID.</summary>
    public required SidePrizeFundWinnerId Id { get; init; }
    /// <summary>Who won.</summary>
    public required BowlerId BowlerId { get; init; }
    internal Bowler Bowler { get; init; } = null!;
    /// <summary>The place they finished among those who can win.</summary>
    public int Place { get; private set; }
    /// <summary>What they were paid.</summary>
    public decimal Amount { get; private set; }
    /// <summary>Whether the money went to SMART.</summary>
    public bool IsScholarship { get; private set; }

    internal static SidePrizeFundWinner Create(SidePrizeFundWinnerDefinition d)
    {
        var winner = new SidePrizeFundWinner { Id = SidePrizeFundWinnerId.New(), BowlerId = d.BowlerId };
        winner.Set(d);
        return winner;
    }

    internal void Set(SidePrizeFundWinnerDefinition d)
    {
        Place = d.Place;
        Amount = d.Amount;
        IsScholarship = d.IsScholarship;
    }
}
