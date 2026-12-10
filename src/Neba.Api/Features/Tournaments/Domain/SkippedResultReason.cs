using Ardalis.SmartEnum;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Why a results sync left a Software result row out of a tournament's results.</summary>
public sealed class SkippedResultReason
    : SmartEnum<SkippedResultReason>
{
    /// <summary>The Software bowler has no website bowler.</summary>
    public static readonly SkippedResultReason UnmappedBowler = new(SkippedResultReasonValues.UnmappedBowler, 0);

    /// <summary>The Software holds more than one result row for the bowler.</summary>
    public static readonly SkippedResultReason DuplicateRows = new(SkippedResultReasonValues.DuplicateRows, 1);

    /// <summary>The row has no place the website can store.</summary>
    public static readonly SkippedResultReason CannotBePlaced = new(SkippedResultReasonValues.CannotBePlaced, 2);

    /// <summary>The tournament refused the result; <see cref="SkippedTournamentResult.ErrorCode"/> says why.</summary>
    public static readonly SkippedResultReason Rejected = new(SkippedResultReasonValues.Rejected, 3);

    private SkippedResultReason(string name, int value)
        : base(name, value)
    { }
}