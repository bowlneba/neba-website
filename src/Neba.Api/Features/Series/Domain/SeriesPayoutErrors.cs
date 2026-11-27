using ErrorOr;

namespace Neba.Api.Features.Series.Domain;

internal static class SeriesPayoutErrors
{
    public const string PayoutPositionsKey = "PayoutPositions";

    public static readonly Error PositionInvalid = Error.Validation(
        code: "Series.PrizeFund.PositionInvalid",
        description: $"A position must be from 1 to {SeriesPayoutRules.MaxPosition}.");

    public static readonly Error AmountInvalid = Error.Validation(
        code: "Series.PrizeFund.AmountInvalid",
        description: "An amount must be from 0 to 99,999.99 with at most two decimals.");

    public static readonly Error DuplicatePosition = Error.Validation(
        code: "Series.PrizeFund.DuplicatePosition",
        description: "A position is listed more than once.");

    public static Error AmountsMissing(int[] positions) => Error.Conflict(
        code: "Series.PrizeFund.Missing",
        description: $"Set a payout amount for position(s) {string.Join(", ", positions)} first.",
        metadata: Positions(positions));

    public static Error NotPaid(int[] positions) => Error.Conflict(
        code: "Series.Payouts.NotPaid",
        description: $"Position(s) {string.Join(", ", positions)} have no saved payout.",
        metadata: Positions(positions));

    public static Error NotSettledHere(int[] positions) => Error.Validation(
        code: "Series.Payouts.NotSettledHere",
        description: $"Position(s) {string.Join(", ", positions)} are not paid by this step.");

    public static Error AlreadySaved(int[] positions) => Error.Conflict(
        code: "Series.Payouts.AlreadySaved",
        description: $"Position(s) {string.Join(", ", positions)} were already saved with a different amount. Reload, then correct the payout.",
        metadata: Positions(positions));

    public static readonly Error AmountsNotAllowed = Error.Forbidden(
        code: "Series.Payouts.AmountsNotAllowed",
        description: "Changing a payout amount requires Series.ManagePayouts.");

    public static readonly Error NoFinale = Error.Validation(
        code: "Series.Finale.None",
        description: "This Series has no Finale.");

    public static readonly Error PlacementNotOfficial = Error.Conflict(
        code: "Series.Finale.PlacementNotOfficial",
        description: "The Placement tournament must be official first.");

    public static readonly Error FinaleAlreadyOfficial = Error.Conflict(
        code: "Series.Finale.AlreadyOfficial",
        description: "The Finale is official, so finalists can no longer be replaced.");

    public static readonly Error PlacementStale = Error.Conflict(
        code: "Series.Finale.PlacementStale",
        description: "The Placement tournament is stale. Recompute it before marking the Finale official.");

    public static readonly Error OrderNotEntered = Error.Conflict(
        code: "Series.Finale.OrderNotEntered",
        description: "Enter the Finale finishing order first.");

    public static readonly Error OrderConfirmationRequired = Error.Conflict(
        code: "Series.Finale.OrderConfirmationRequired",
        description: "The Finale is official. Changing the order clears the finalist payouts and the Official mark. Confirm to continue.");

    public static readonly Error BowlerNotPositioned = Error.Validation(
        code: "Series.Finale.BowlerNotPositioned",
        description: "A bowler has no Series Position.");

    public static readonly Error NotCurrentFinalists = Error.Conflict(
        code: "Series.Finale.Order.NotCurrentFinalists",
        description: "The finishing order must list exactly the current finalists.");

    public static readonly Error OutgoingNotFinalist = Error.Conflict(
        code: "Series.Finale.Replacement.OutgoingNotFinalist",
        description: "The bowler being replaced is not a finalist.");

    public static readonly Error IncomingAlreadyFinalist = Error.Conflict(
        code: "Series.Finale.Replacement.IncomingAlreadyFinalist",
        description: "The replacement bowler is already a finalist.");

    private static Dictionary<string, object> Positions(int[] positions)
        => new() { { PayoutPositionsKey, positions } };
}
