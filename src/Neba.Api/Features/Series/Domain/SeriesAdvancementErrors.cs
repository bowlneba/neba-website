using ErrorOr;

namespace Neba.Api.Features.Series.Domain;

internal static class SeriesAdvancementErrors
{
    public const string OfficialStageOrdersKey = "OfficialStageOrders";

    public static readonly Error VersionConflict = Error.Conflict(
        code: "Series.Version.Conflict",
        description: "This Series changed after you loaded it. Reload and try again.");

    public static readonly Error ConcurrentChange = Error.Conflict(
        code: "Series.ConcurrentChange",
        description: "Another change to this Series was saved first. Reload and try again.");

    public static readonly Error SaveConflict = Error.Conflict(
        code: "Series.Save.Conflict",
        description: "Another save took one of this Series' tournaments, orders or field bowlers first. Reload and try again.");

    public static readonly Error Busy = Error.Conflict(
        code: "Series.Advancement.Busy",
        description: "Advancement for this Series is running. Try again in a moment.");

    public static Error StageNotFound(SeriesStageId id) => Error.NotFound(
        code: "Series.Advancement.StageNotFound",
        description: "Tournament not found.",
        metadata: new Dictionary<string, object> { { "StageId", id.ToString() } });

    public static readonly Error NotQualifyingStage = Error.Validation(
        code: "Series.Override.StageNotQualifying",
        description: "Overrides apply to Qualifying tournaments only.");

    public static Error StageNotComputed(StageStatus status) => Error.Conflict(
        code: "Series.Override.StageNotComputed",
        description: status == StageStatus.Official
            ? "This tournament is official. Recompute it from the Series page before changing it."
            : "This tournament has not been computed yet.");

    public static readonly Error OfficialStageNotComputed = Error.Conflict(
        code: "Series.Official.StageNotComputed",
        description: "This tournament has not been computed yet.");

    public static readonly Error OfficialStageStale = Error.Conflict(
        code: "Series.Official.StageStale",
        description: "An earlier tournament changed after this one was computed. Recompute from that tournament first.");

    public static readonly Error OfficialAwaitingPointsList = Error.Conflict(
        code: "Series.Official.AwaitingPointsList",
        description: "The Bowler of the Year point list must be official first.");

    public static readonly Error NoPointsList = Error.Validation(
        code: "Series.PointsList.None",
        description: "A Series with no Qualifying tournament has no point list.");

    public static readonly Error PointsListNotComputed = Error.Conflict(
        code: "Series.PointsList.NotComputed",
        description: "The point list has not been computed yet.");

    public static readonly Error PointsListStale = Error.Conflict(
        code: "Series.PointsList.Stale",
        description: "The point list is out of date. Recompute it first.");

    public static Error PointsListNotEditable(StageStatus status) => Error.Conflict(
        code: "Series.PointsList.NotEditable",
        description: status == StageStatus.Official
            ? "The point list is official. Recompute it from the Series page before changing it."
            : "The point list has not been computed yet.");

    public static readonly Error PointsRequired = Error.Validation(
        code: "Series.PointsList.PointsRequired",
        description: "Enter the bowler's points, above zero.");

    public static Error OfficialEarlierStageNotOfficial(int order) => Error.Conflict(
        code: "Series.Official.EarlierStageNotOfficial",
        description: $"Tournament {order} must be official first.");

    public static readonly Error NoResultRow = Error.Validation(
        code: "Series.Override.NoResultRow",
        description: "The bowler has no result in this tournament.");

    public static readonly Error BowlerAlreadyInField = Error.Conflict(
        code: "Series.Override.BowlerAlreadyInField",
        description: "The bowler is already in the Series Field.");

    public static readonly Error OverrideExists = Error.Conflict(
        code: "Series.Override.Exists",
        description: "This bowler already has an override on this tournament. Remove it first.");

    public static readonly Error BowlerNotInSlot = Error.Validation(
        code: "Series.Override.BowlerNotInSlot",
        description: "The bowler does not hold a filled slot in this tournament.");

    public static readonly Error OverrideReasonRequired = Error.Validation(
        code: "Series.Override.Reason.Required",
        description: "A reason is required.");

    public static Error OverrideReasonTooLong(int maxLength) => Error.Validation(
        code: "Series.Override.Reason.TooLong",
        description: $"The reason must be {maxLength} characters or fewer.");

    public static Error ConfirmationRequired(
        IReadOnlyCollection<int> officialOrders, IReadOnlyList<string>? alsoCleared = null, bool includesPointsList = false)
    {
        var cleared = alsoCleared switch
        {
            null or { Count: 0 } => string.Empty,
            { Count: 1 } => $" This also clears {alsoCleared[0]}.",
            _ => $" This also clears {string.Join(", ", alsoCleared.Take(alsoCleared.Count - 1))} and {alsoCleared[^1]}.",
        };

        List<string> official = [];
        if (includesPointsList)
        {
            official.Add("The point list");
        }

        if (officialOrders.Count > 0)
        {
            var noun = officialOrders.Count == 1 ? "tournament" : "tournaments";
            noun = includesPointsList ? noun : char.ToUpperInvariant(noun[0]) + noun[1..];
            official.Add($"{noun} {string.Join(", ", officialOrders)}");
        }

        var one = officialOrders.Count + (includesPointsList ? 1 : 0) == 1;

        return Error.Conflict(
            code: "Series.Recompute.ConfirmationRequired",
            description: $"{string.Join(" and ", official)} {(one ? "is" : "are")} official. Recomputing resets {(one ? "it" : "them")} to Computed.{cleared} Confirm to continue.",
            metadata: new Dictionary<string, object> { { OfficialStageOrdersKey, officialOrders.ToArray() } });
    }

    public static readonly Error StageNotSurvivor = Error.Validation(
        code: "Series.Squad.StageNotSurvivor",
        description: "Only a Survivor tournament has a squad.");

    public static readonly Error SquadNotInTournament = Error.Validation(
        code: "Series.Squad.NotInTournament",
        description: "The squad does not belong to this tournament.");

    // Invariants of the stored output types. Computed data should never trip these.
    public static readonly Error EntryInvalid = Error.Validation(
        code: "Series.FieldEntry.Invalid",
        description: "A tournament entry needs a place; a Bowler of the Year point list entry needs points above zero and no place.");

    public static readonly Error PositionInvalid = Error.Validation(
        code: "Series.Position.Invalid",
        description: "A position must be above zero.");

    public static readonly Error OutcomeInvalid = Error.Validation(
        code: "Series.SurvivorOutcome.Invalid",
        description: "A block total cannot be negative, and an advancing bowler needs one.");
}
