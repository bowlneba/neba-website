using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain.FinalsCuts;

/// <summary>How much of a tournament's match play has come over from the organization management software.</summary>
internal enum FinalsMatchPlayState
{
    None,

    /// <summary>Fewer finalists than the highest round: the byes have not been seen yet.</summary>
    PlayInOnly,

    ComeOver,
}

internal sealed record FinalsMatchPlayFinalist(Ulid BowlerId, Name Name, int? Seed);

/// <summary>A finalist's part in a match.</summary>
/// <param name="BowlerId">The finalist.</param>
/// <param name="Won">Whether they advanced.</param>
/// <param name="Forfeited">Whether they forfeited.</param>
/// <param name="Games">In game order; empty when none was recorded.</param>
/// <param name="TieBreakerScore">The roll-off total; null without one.</param>
internal sealed record FinalsMatchCompetitor(
    Ulid BowlerId, bool Won, bool Forfeited, IReadOnlyList<int> Games, int? TieBreakerScore)
{
    public int? Total => Games.Count == 0 ? null : Games.Sum();
}

/// <summary>The finalists compared with each other in one round.</summary>
/// <param name="Round">Competitors left.</param>
/// <param name="MatchNumber">Position within the round, from 1.</param>
/// <param name="AdvancingCount">How many advance.</param>
/// <param name="Competitors">The finalists in the match.</param>
internal sealed record FinalsMatch(
    int Round, int MatchNumber, int AdvancingCount, IReadOnlyList<FinalsMatchCompetitor> Competitors)
{
    /// <summary>Those whose total is held by someone who advanced and someone who did not.</summary>
    public IReadOnlySet<Ulid> Tied => Competitors
        .Where(c => !c.Forfeited && c.Total is not null)
        .GroupBy(c => c.Total)
        .Where(total => total.Any(c => c.Won) && total.Any(c => !c.Won))
        .SelectMany(total => total.Select(c => c.BowlerId))
        .ToHashSet();
}

/// <summary>A tournament's finals as match play has them.</summary>
/// <param name="State">How much has come over.</param>
/// <param name="FieldSize">The highest round in the matches; 0 with none.</param>
/// <param name="Finalists">Only those in the matches saved so far.</param>
/// <param name="Matches">Highest round first.</param>
internal sealed record FinalsMatchPlay(
    FinalsMatchPlayState State,
    int FieldSize,
    IReadOnlyList<FinalsMatchPlayFinalist> Finalists,
    IReadOnlyList<FinalsMatch> Matches)
{
    public static FinalsMatchPlay Create(
        IReadOnlyList<FinalsMatchPlayFinalist> finalists, IReadOnlyList<FinalsMatch> matches)
    {
        if (matches.Count == 0)
        {
            return new(FinalsMatchPlayState.None, 0, finalists, matches);
        }

        var fieldSize = matches.Max(m => m.Round);
        var state = finalists.Count < fieldSize ? FinalsMatchPlayState.PlayInOnly : FinalsMatchPlayState.ComeOver;

        return new(state, fieldSize, finalists, matches);
    }
}
