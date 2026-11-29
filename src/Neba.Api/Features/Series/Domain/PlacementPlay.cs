using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Series.Domain;

/// <summary>How the bowlers did in the Placement Round's tournament, beyond their finishing places.</summary>
public sealed record PlacementPlay
{
    /// <summary>Why match play could not be read, or null when it was read. Nothing may be calculated while set.</summary>
    public string? Problem { get; init; }

    /// <summary>How far each match play bowler got. Empty when the tournament had no match play.</summary>
    public required IReadOnlyDictionary<BowlerId, MatchPlayFinish> MatchPlay { get; init; }

    /// <summary>Each bowler's highest qualifying block.</summary>
    public required IReadOnlyDictionary<BowlerId, QualifyingBlock> Blocks { get; init; }

    /// <summary>Read, with no match play and no blocks.</summary>
    public static PlacementPlay None { get; } = new()
    {
        MatchPlay = new Dictionary<BowlerId, MatchPlayFinish>(),
        Blocks = new Dictionary<BowlerId, QualifyingBlock>(),
    };

    /// <summary>The data could not be read.</summary>
    public static PlacementPlay Unavailable(string problem)
        => None with { Problem = problem };
}

/// <summary>
/// Where a bowler's match play ended. <paramref name="Round"/> is the number of bowlers left, so a smaller one went further;
/// <see cref="ChampionRound"/> for a bowler who never lost. <paramref name="Score"/> is from the match lost (the champion's
/// from the last match won), or null when none was recorded.
/// </summary>
public sealed record MatchPlayFinish(int Round, int? Score)
{
    /// <summary>The champion's round.</summary>
    public const int ChampionRound = 0;
}

/// <summary>A bowler's highest qualifying block and that block's high game.</summary>
public sealed record QualifyingBlock(int Score, int HighGame);
