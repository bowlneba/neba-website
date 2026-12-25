using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A side cut a tournament has. Side cuts that share a priority are combined into one pool.</summary>
public sealed class TournamentSideCut
{
    /// <summary>The highest priority number.</summary>
    public const int MaxPriority = 100;

    /// <summary>The highest ratio.</summary>
    public const int MaxRatio = 100;

    internal Tournament Tournament { get; init; } = null!;

    /// <summary>The side cut this is.</summary>
    public required SideCutId SideCutId { get; init; }

    internal SideCut SideCut { get; init; } = null!;

    /// <summary>A bowler belongs to the side cut with the lowest priority number they fit.</summary>
    public int Priority { get; private set; }

    /// <summary>One spot for this many entries.</summary>
    public int Ratio { get; private set; }

    internal static ErrorOr<TournamentSideCut> Create(
        SideCutId sideCutId, int priority, int ratio, SideCut? sideCut = null)
    {
        var check = Validate(priority, ratio);
        return check.IsError
            ? check.Errors
            : new TournamentSideCut
            {
                SideCutId = sideCutId,
                Priority = priority,
                Ratio = ratio,
                SideCut = sideCut!
            };
    }

    internal ErrorOr<Success> Change(int priority, int ratio)
    {
        var check = Validate(priority, ratio);
        if (!check.IsError)
        {
            (Priority, Ratio) = (priority, ratio);
        }

        return check;
    }

    private static ErrorOr<Success> Validate(int priority, int ratio)
    {
        if (priority is < 1 or > MaxPriority)
        {
            return TournamentErrors.SideCutPriorityOutOfRange;
        }

        return ratio is < 1 or > MaxRatio ? TournamentErrors.SideCutRatioOutOfRange : Result.Success;
    }
}
