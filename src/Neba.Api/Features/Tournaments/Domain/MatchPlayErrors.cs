using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
namespace Neba.Api.Features.Tournaments.Domain;

internal static class MatchPlayErrors
{
    public static Error NotSingles => Error.Validation("Tournament.MatchPlay.NotSingles", "Match play is recorded for singles tournaments only.");
    public static Error WonAndForfeited => Error.Validation("MatchCompetitor.WonAndForfeited", "A forfeit cannot be a win.");
    public static Error ForfeitReasonInvalid => Error.Validation("MatchCompetitor.ForfeitReason.Invalid", "A reason needs a forfeit and at most 200 characters.");
    public static Error GameDuplicated => Error.Validation("MatchCompetitor.Scores.Duplicated", "A game number appears twice.");

    public static Error TieBreakerScoreInvalid
        => Error.Validation("MatchCompetitor.TieBreakerScore.Invalid", "A tie breaker score must be 0 or more.");

    public static Error SeedInvalid(BowlerId bowlerId, int seed)
        => Error.Validation("TournamentFinalist.Seed.Invalid", "A seed must be 1 or more.",
            new() { ["BowlerId"] = bowlerId.ToString(), ["Seed"] = seed });

    public static Error FinalistDuplicated(BowlerId bowlerId)
        => Error.Validation("Tournament.Finalists.Duplicated", "A bowler is a finalist twice.",
            new() { ["BowlerId"] = bowlerId.ToString() });

    public static Error SeedDuplicated(int seed)
        => Error.Validation("Tournament.Finalists.SeedDuplicated", "Two finalists have one seed.", new() { ["Seed"] = seed });

    public static Error GameScoreInvalid(short gameNumber, int score)
        => Error.Validation("MatchGameScore.Invalid", "A game is 1 or more and a score is 0 to 300.",
            new() { ["Game"] = gameNumber, ["Score"] = score });

    public static Error MatchNumbersInvalid(short round, short match) => ForMatch("Match.Numbers.Invalid", "Round, match and advancing count must be 1 or more.", round, match);
    public static Error MatchDuplicated(short round, short match) => ForMatch("Tournament.Matches.Duplicated", "A match appears twice.", round, match);
    public static Error CompetitorDuplicated(short round, short match) => ForMatch("Match.Competitors.Duplicated", "A finalist is in a match twice.", round, match);
    public static Error CompetitorNotFinalist(short round, short match) => ForMatch("Match.Competitors.NotFinalist", "A competitor is not a finalist of this tournament.", round, match);
    public static Error AdvancingInvalid(short round, short match) => ForMatch("Match.AdvancingCount.Invalid", "More advance than compete, or more won than advance.", round, match);

    public static Error ForfeitReasonDropped(BowlerId bowlerId, short round)
        => Error.Conflict("Tournament.MatchPlay.ForfeitReasonDropped", "This change would lose a recorded forfeit reason.",
            new() { ["BowlerId"] = bowlerId.ToString(), ["Round"] = round });

    private static Error ForMatch(string code, string description, short round, short match)
        => Error.Validation(code, description, new() { ["Round"] = round, ["Match"] = match });
}