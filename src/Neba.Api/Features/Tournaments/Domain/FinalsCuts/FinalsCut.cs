namespace Neba.Api.Features.Tournaments.Domain.FinalsCuts;

/// <summary>Who makes the finals, and how.</summary>
/// <remarks>
/// <c>Field</c>: The field counted from entries; null when there is no finals ratio. <c>FinalistCount</c>: Seed 64
/// or better, plus held spots. <c>IsProjected</c>: A squad is still to bowl. <c>AtLarge</c>: Null when there is no
/// finals ratio. <c>Seeds</c>: Empty on a projected cut. <c>UnknownCount</c>: Bowlers in no side cut because their
/// record cannot say whether they fit one. <c>ReEntries</c>: Bowlers with two or more entries. <c>BestTotals</c>:
/// Each bowler's highest finished total, which seeds them. <c>UnbowledEntries</c>: The squads still to bowl that
/// each bowler is entered in.
/// </remarks>
internal sealed record FinalsCut(
    int Entries,
    int Bowlers,
    int? Field,
    int FinalistCount,
    bool IsProjected,
    IReadOnlyList<FinalsCutSquadResult> Squads,
    IReadOnlyList<FinalsCutPool> Pools,
    FinalsCutAtLarge? AtLarge,
    IReadOnlyList<FinalsRollOff> RollOffs,
    IReadOnlyList<FinalsCutBowler> Cashers,
    IReadOnlyList<FinalsSeed> Seeds,
    IReadOnlyList<FinalsCutBowler> FirstFiveOut,
    int UnknownCount,
    IReadOnlySet<Ulid> ReEntries,
    IReadOnlyDictionary<Ulid, int> BestTotals,
    IReadOnlyDictionary<Ulid, IReadOnlyList<SquadId>> UnbowledEntries);

internal sealed record FinalsCutBowler(Ulid CompetitorId, int Total);

/// <summary>One squad's cut.</summary>
/// <remarks>
/// <c>IsScored</c>: False for a squad still to bowl, which holds its spots. <c>Spots</c>: The squad's spots, or the
/// spots it holds.
/// </remarks>
internal sealed record FinalsCutSquadResult(
    SquadId SquadId,
    int Entries,
    int Spots,
    int? CutScore,
    bool IsScored,
    IReadOnlyList<FinalsCutQualifier> Qualifiers);

/// <summary>A bowler who made a squad cut.</summary>
/// <remarks>
/// <c>AdvancedInSquadId</c>: The earlier squad this bowler already advanced from.
/// </remarks>
internal sealed record FinalsCutQualifier(Ulid CompetitorId, int Total, SquadId? AdvancedInSquadId);

/// <summary>How a bowler who fills a side cut spot stands without it.</summary>
internal enum FinalsPoolMark
{
    /// <summary>In only through the side cut.</summary>
    SideCutOnly,

    /// <summary>Also made a squad cut.</summary>
    Squad,

    /// <summary>Also made, or would have made, at large.</summary>
    AtLarge,
}

internal sealed record FinalsPoolBowler(Ulid CompetitorId, int Total, FinalsPoolMark Mark);

/// <summary>Entries a side cut with no spot passed to a later one.</summary>
internal sealed record FinalsPoolTransfer(int FromPool, int Count);

/// <summary>A side cut pool's cut.</summary>
/// <remarks>
/// <c>CutScore</c>: The lowest total that filled a spot. <c>CountedIn</c>: For a pool with no spot, the pools its
/// entries counted in instead. <c>TakenIn</c>: The entries this pool counted from pools with no spot.
/// </remarks>
internal sealed record FinalsCutPool(
    int Entries,
    int Spots,
    int? CutScore,
    IReadOnlyList<FinalsPoolBowler> Bowlers,
    IReadOnlyList<int> CountedIn,
    IReadOnlyList<FinalsPoolTransfer> TakenIn);

/// <summary>The at large cut.</summary>
/// <remarks>
/// <c>CutScore</c>: The lowest total that got in at large. <c>CutScoreWithoutSideCuts</c>: 2026 only: where the
/// line would fall with no side cuts.
/// </remarks>
internal sealed record FinalsCutAtLarge(
    int Spots,
    int? CutScore,
    int? CutScoreWithoutSideCuts,
    IReadOnlyList<FinalsCutBowler> Bowlers);

internal enum FinalsRollOffKind
{
    AtLarge,
    SideCut,
    LastSeed,
}

/// <summary>A side cut's share of an at large roll-off.</summary>
internal sealed record FinalsPoolMinimum(int Pool, int Count);

/// <summary>A tie that decides who gets in.</summary>
/// <remarks>
/// <c>Pool</c>: The side cut pool, for a side cut roll-off. <c>Total</c>: The score they are tied on.
/// <c>OthersCashing</c>: How many of those who lose it take a cash spot.
/// </remarks>
internal sealed record FinalsRollOff(
    FinalsRollOffKind Kind,
    int? Pool,
    int Total,
    IReadOnlyList<Ulid> Bowlers,
    int Spots,
    IReadOnlyList<FinalsPoolMinimum> Minimums,
    int OthersCashing = 0);

/// <summary>One seed: a bowler, or a spot that a roll-off has still to fill.</summary>
internal sealed record FinalsSeed(int Number, Ulid? CompetitorId, FinalsRollOff? RollOff);