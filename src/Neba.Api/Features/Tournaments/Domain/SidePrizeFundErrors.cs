using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class SidePrizeFundErrors
{
    public static readonly Error NameInvalid = Error.Validation(
        code: "SidePrizeFund.NameInvalid",
        description: "Enter a name of up to 100 characters.");

    public static readonly Error RuleRequired = Error.Validation(
        code: "SidePrizeFund.RuleRequired",
        description: "Set an age or gender rule.");

    public static readonly Error AgeRangeInvalid = Error.Validation(
        code: "SidePrizeFund.AgeRangeInvalid",
        description: "The ages are not a valid range.");

    public static readonly Error DuplicateSponsor = Error.Validation(
        code: "SidePrizeFund.DuplicateSponsor",
        description: "Each sponsor gets one line.");

    public static readonly Error AmountInvalid = Error.Validation(
        code: "SidePrizeFund.AmountInvalid",
        description: "Enter amounts above zero and no more than $99,999.99.");

    public static readonly Error PlacesNotConsecutive = Error.Validation(
        code: "SidePrizeFund.PlacesNotConsecutive",
        description: "Places must run 1, 2, 3 with no gaps.");

    public static readonly Error PlacesMustEqualMoney = Error.Validation(
        code: "SidePrizeFund.PlacesMustEqualMoney",
        description: "The places must add up to the fund's money, which must be above zero.");

    public static readonly Error PlaceInvalid = Error.Validation(
        code: "SidePrizeFund.PlaceInvalid",
        description: "A winner's place starts at 1.");

    public static readonly Error DuplicateWinner = Error.Validation(
        code: "SidePrizeFund.DuplicateWinner",
        description: "A bowler appears twice.");

    public static readonly Error NotInTournament = Error.Validation(
        code: "SidePrizeFund.NotInTournament",
        description: "That bowler has no result in this tournament.");

    public static readonly Error NotEligible = Error.Validation(
        code: "SidePrizeFund.NotEligible",
        description: "That bowler does not meet this fund's rules, or their record lacks a birth date or gender.");

    public static readonly Error SponsorNotFound = Error.Validation(
        code: "SidePrizeFund.SponsorNotFound",
        description: "That sponsor does not exist.");

    public static readonly Error SinglesOnly = Error.Conflict(
        code: "SidePrizeFund.SinglesOnly",
        description: "Only singles tournaments can have side prize funds.");

    public static readonly Error NotOpen = Error.Conflict(
        code: "SidePrizeFund.NotOpen",
        description: "The tournament must be completed and have its results.");

    public static readonly Error DuplicateName = Error.Conflict(
        code: "SidePrizeFund.DuplicateName",
        description: "This tournament already has a fund with that name.");

    public static readonly Error Busy = Error.Conflict(
        code: "SidePrizeFund.Busy",
        description: "Someone else is saving this tournament's funds. Try again.");

    public static readonly Error NotFound = Error.NotFound(
        code: "SidePrizeFund.NotFound",
        description: "The side prize fund was not found.");
}
