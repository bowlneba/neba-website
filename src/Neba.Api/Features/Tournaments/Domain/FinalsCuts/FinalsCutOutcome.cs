namespace Neba.Api.Features.Tournaments.Domain.FinalsCuts;

/// <summary>What match play says about a bowler on the cut sheet.</summary>
internal enum FinalsCutMark
{
    /// <summary>Won the roll-off.</summary>
    Advanced,

    /// <summary>Won the roll-off or took an open spot: the data cannot tell which.</summary>
    InFinals,

    DidNotBowlFinals,
}

/// <summary>The calculated cut compared with the bowlers in match play.</summary>
/// <param name="Marks">By bowler. A bowler with nothing to note is left out.</param>
/// <param name="Replacements">In match play without having been calculated, to be listed at large.</param>
internal sealed record FinalsCutOutcome(
    IReadOnlyDictionary<Ulid, FinalsCutMark> Marks, IReadOnlyList<Ulid> Replacements)
{
    public static FinalsCutOutcome None { get; } = new(new Dictionary<Ulid, FinalsCutMark>(), []);

    public static FinalsCutOutcome Compare(FinalsCut cut, FinalsMatchPlay matchPlay)
    {
        ArgumentNullException.ThrowIfNull(cut);
        ArgumentNullException.ThrowIfNull(matchPlay);

        // Until every finalist has been seen, a missing bowler may simply have a bye.
        if (matchPlay.State != FinalsMatchPlayState.ComeOver)
        {
            return None;
        }

        var bowled = matchPlay.Finalists.Select(f => f.BowlerId).ToHashSet();
        var marks = new Dictionary<Ulid, FinalsCutMark>();

        foreach (var rollOff in cut.RollOffs)
        {
            var through = rollOff.Bowlers.Where(bowled.Contains).ToList();
            var mark = through.Count > rollOff.Spots ? FinalsCutMark.InFinals : FinalsCutMark.Advanced;
            through.ForEach(bowler => marks[bowler] = mark);
        }

        var rolled = cut.RollOffs.SelectMany(r => r.Bowlers).ToHashSet();

        // Those who only cash are not finalists.
        var calculated = cut.Squads.SelectMany(s => s.Qualifiers).Select(q => q.CompetitorId)
            .Concat(cut.Pools.SelectMany(p => p.Bowlers).Select(b => b.CompetitorId))
            .Concat(cut.AtLarge?.Bowlers.Select(b => b.CompetitorId) ?? [])
            .Except(cut.Cashers.Select(c => c.CompetitorId))
            .ToHashSet();

        foreach (var bowler in calculated.Where(bowler => !bowled.Contains(bowler) && !rolled.Contains(bowler)))
        {
            marks[bowler] = FinalsCutMark.DidNotBowlFinals;
        }

        return new(marks,
        [
            .. matchPlay.Finalists.Select(f => f.BowlerId)
                .Where(bowler => !calculated.Contains(bowler) && !rolled.Contains(bowler))
        ]);
    }
}
