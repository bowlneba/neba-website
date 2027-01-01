using ErrorOr;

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

    internal static ErrorOr<SidePrizeFundWinner> Create(SidePrizeFundWinnerDefinition d)
    {
        if (d.Place < 1)
        {
            return SidePrizeFundErrors.PlaceInvalid;
        }

        if (d.Amount is <= 0 or > SidePrizeFund.MaximumAmount)
        {
            return SidePrizeFundErrors.AmountInvalid;
        }

        return new SidePrizeFundWinner
        {
            Id = SidePrizeFundWinnerId.New(),
            BowlerId = d.BowlerId,
            Place = d.Place,
            Amount = d.Amount,
            IsScholarship = d.IsScholarship
        };
    }

    /// <summary>Takes the values of a winner already checked by <see cref="Create"/>.</summary>
    internal void Set(SidePrizeFundWinner checkedWinner)
    {
        Place = checkedWinner.Place;
        Amount = checkedWinner.Amount;
        IsScholarship = checkedWinner.IsScholarship;
    }
}