using ErrorOr;
namespace Neba.Api.Legacy.Tournaments;

internal static class LegacyMatchPlayErrors
{
    public static Error NotLinked => Error.Validation("MatchPlaySync.TournamentNotLinked", "No website tournament is linked to this Software tournament.");

    public static Error BowlersNotLinked(IEnumerable<int> legacyBowlerIds)
        => Error.Validation("MatchPlaySync.BowlersNotLinked", "Some bowlers are not linked to the website.",
            new() { ["LegacyBowlerIds"] = Discord.DiscordFieldFormatter.JoinIds(legacyBowlerIds) });

    public static Error NoRound(LegacyMatchPlayRow row) => ForRow("MatchPlaySync.NoRound", "A row has no round. Pick its round again in the Software.", row);
    public static Error TooManyGames(LegacyMatchPlayRow row) => ForRow("MatchPlaySync.TooManyGames", "A singles row has more than 2 games.", row);
    public static Error ForfeitWon(LegacyMatchPlayRow row) => ForRow("MatchPlaySync.ForfeitWon", "A score of 1 (forfeit) is marked as a win.", row);
    public static Error DuplicateRow(LegacyMatchPlayRow row) => ForRow("MatchPlaySync.DuplicateRow", "A bowler is in a round twice.", row);
    public static Error UnexpectedBowler(LegacyMatchPlayRow row) => ForRow("MatchPlaySync.UnexpectedBowler", "A bowler in this round did not advance to it, or is in the wrong position.", row);

    public static Error UnknownRound(int round) => ForRound("MatchPlaySync.UnknownRound", "A round does not fit this finals.", round);
    public static Error TooManyRows(int round) => ForRound("MatchPlaySync.TooManyRows", "A round has too many rows.", round);
    public static Error IncompleteEarlierRound(int round) => ForRound("MatchPlaySync.IncompleteEarlierRound", "A round is incomplete but a later one has rows.", round);
    public static Error WinnerCount(int round) => ForRound("MatchPlaySync.WinnerCount", "A match or round has the wrong number of winners.", round);
    public static Error LowerScoreWon(int round) => ForRound("MatchPlaySync.LowerScoreWon", "A winner scored less than someone who lost.", round);
    public static Error SecondFinalNotDue => ForRound("MatchPlaySync.SecondFinalNotDue", "A second final is entered, but the winners bracket winner won the first.", 107);

    private static Error ForRow(string code, string description, LegacyMatchPlayRow row)
        => Error.Validation(code, description, new() { ["Round"] = row.Round, ["LegacyBowlerId"] = row.BowlerId });

    private static Error ForRound(string code, string description, int round)
        => Error.Validation(code, description, new() { ["Round"] = round });
}
