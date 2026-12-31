using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>One prize on a tournament's list that its results do not hold on their own line.</summary>
public sealed class TournamentSidePrize
{
    /// <summary>What the high qualifier is paid.</summary>
    public const decimal DefaultHighQualifierAmount = 75m;

    /// <summary>The most one prize can hold.</summary>
    public const decimal MaximumAmount = 9999.99m;

    /// <summary>The row's ID.</summary>
    public required TournamentSidePrizeId Id { get; init; }
    /// <summary>What the prize is for.</summary>
    public required SidePrizeKind Kind { get; init; }
    /// <summary>Why a ball was given; null for cash.</summary>
    public BallPrizeReason? BallReason { get; init; }
    /// <summary>Who won it.</summary>
    public required BowlerId BowlerId { get; init; }
    internal Bowler Bowler { get; init; } = null!;
    /// <summary>The cash; null for a ball.</summary>
    public decimal? Amount { get; private set; }

    /// <summary>Whether the money is earnings that no result already holds.</summary>
    public bool CountsAsEarnings { get; private set; }

    /// <summary>Whether the money went to SMART.</summary>
    public bool IsScholarship { get; private set; }

    internal static ErrorOr<TournamentSidePrize> Create(SidePrizeDefinition definition, bool teamEvent)
    {
        var prize = new TournamentSidePrize
        {
            Id = TournamentSidePrizeId.New(),
            Kind = definition.Kind,
            BallReason = definition.BallReason,
            BowlerId = definition.BowlerId
        };

        var set = prize.Set(definition, teamEvent);

        return set.IsError ? set.Errors : prize;
    }

    internal ErrorOr<Success> Set(SidePrizeDefinition definition, bool teamEvent)
    {
        if ((Kind == SidePrizeKind.Ball) != (definition.BallReason is not null))
        {
            return TournamentPrizeListErrors.BallReason;
        }

        var cashStaffEnter = Kind == SidePrizeKind.HighQualifier
            || Kind == SidePrizeKind.HighSideCut
            || Kind == SidePrizeKind.TitleEntryCash
            || Kind == SidePrizeKind.UnusedEntry;

        if (cashStaffEnter && definition.Amount is not > 0)
        {
            return TournamentPrizeListErrors.AmountRequired;
        }

        // One-bowler title cash is inside the place money, which already counts.
        var counts = Kind == SidePrizeKind.HighSideCut
            || Kind == SidePrizeKind.UnusedEntry
            || (Kind == SidePrizeKind.TitleEntryCash && teamEvent);

        if (definition.IsScholarship && !counts)
        {
            return TournamentPrizeListErrors.NoScholarshipOfItsOwn;
        }

        Amount = cashStaffEnter ? definition.Amount : null;
        CountsAsEarnings = counts;
        IsScholarship = definition.IsScholarship;

        return Result.Success;
    }
}