using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class TournamentPrizeListErrors
{
    public static readonly Error NotOpen = Error.Conflict(
        code: "TournamentPrizeList.NotOpen",
        description: "The tournament must be completed and have its results.");

    public static readonly Error NotSaved = Error.Conflict(
        code: "TournamentPrizeList.NotSaved",
        description: "Save the prize list first.");

    public static readonly Error Busy = Error.Conflict(
        code: "TournamentPrizeList.Busy",
        description: "Someone else is saving or making this list. Try again.");

    public static readonly Error Duplicate = Error.Validation(
        code: "TournamentPrizeList.Duplicate",
        description: "A bowler has the same prize twice.");

    public static readonly Error TooManyHighQualifiers = Error.Validation(
        code: "TournamentPrizeList.TooManyHighQualifiers",
        description: "Too many high qualifiers for this format.");

    public static readonly Error BallReason = Error.Validation(
        code: "TournamentPrizeList.BallReason",
        description: "A ball needs a reason, and only a ball has one.");

    public static readonly Error AmountRequired = Error.Validation(
        code: "TournamentPrizeList.AmountRequired",
        description: "Enter an amount above zero.");

    public static readonly Error NoScholarshipOfItsOwn = Error.Validation(
        code: "TournamentPrizeList.NoScholarshipOfItsOwn",
        description: "This prize takes no SMART mark of its own.");

    public static readonly Error NotInTournament = Error.Validation(
        code: "TournamentPrizeList.NotInTournament",
        description: "That bowler is not in this tournament.");

    public static readonly Error NoSideCutsInTeamEvents = Error.Validation(
        code: "TournamentPrizeList.NoSideCutsInTeamEvents",
        description: "Team events have no side cuts.");

    public static readonly Error NoBalls = Error.Validation(
        code: "TournamentPrizeList.NoBalls",
        description: "This format gives no balls.");

    public static readonly Error NoRaffleInDoubles = Error.Validation(
        code: "TournamentPrizeList.NoRaffleInDoubles",
        description: "Doubles has no raffle ball.");

    public static readonly Error TitleCashNeedsTitle = Error.Validation(
        code: "TournamentPrizeList.TitleCashNeedsTitle",
        description: "Title entry cash goes to a title winner.");

    public static readonly Error UnusedEntryOnlyAtChampions = Error.Validation(
        code: "TournamentPrizeList.UnusedEntryOnlyAtChampions",
        description: "An unused entry is paid only on a Tournament of Champions.");

    public static readonly Error NoUnusedEntry = Error.Validation(
        code: "TournamentPrizeList.NoUnusedEntry",
        description: "That bowler holds no unused entry for this tournament.");

    public static readonly Error ShareTooLarge = Error.Validation(
        code: "TournamentPrizeList.ShareTooLarge",
        description: "Each winner's share, rounded up to a whole dollar, cannot be more than $9,999.");

    public static readonly Error ResultRemoved = Error.Conflict(
        code: "TournamentPrizeList.ResultRemoved",
        description: "A result you marked SMART is no longer in this tournament. Reload the page and try again.");
}