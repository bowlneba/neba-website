using ErrorOr;

using Neba.Api.Contracts.Series;
using Neba.Api.Domain;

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
        description: "Advancement for this Series is running. Try again in a moment.",
        metadata: new Dictionary<string, object> { { SeriesErrors.PropertyKey, SeriesFieldNames.AdvancementBusy } });

    /// <summary>The field name a client matches: the Series did not change, so it must not treat this as a stale page.</summary>
    public const string PlacementPlayKey = SeriesFieldNames.PlacementPlay;

    public static Error PlacementPlayUnavailable(string problem) => Error.Conflict(
        code: "Series.Placement.MatchPlayUnavailable",
        description: $"Match play results for the Placement tournament could not be read, so nothing was changed. {problem}",
        metadata: new Dictionary<string, object>
        {
            { SeriesErrors.PropertyKey, PlacementPlayKey },
            { ErrorMetadataKeys.ContainsPersonalData, true },
        });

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

    private const string NoPointsListCode = "Series.PointsList.None";
    private const string NoPointsListDescription = "A Series with no Qualifying tournament has no point list.";

    /// <summary>A recompute of a Series that has no point list: the same request works once it has one.</summary>
    public static readonly Error NoPointsList = Error.Conflict(NoPointsListCode, NoPointsListDescription);

    /// <summary>A save that names a points tournament but sends no Qualifying tournament: the input itself is wrong.</summary>
    public static readonly Error PointsTournamentNeedsQualifying = Error.Validation(NoPointsListCode, NoPointsListDescription);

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

    public static readonly Error PointsListCannotRebuild = Error.Conflict(
        code: "Series.PointsList.CannotRebuild",
        description: "The point list cannot be recalculated right now, so it cannot be changed. Check that its points tournament is still valid and that its points are ready.");

    public static readonly Error PointsListBowlerNotFound = Error.Validation(
        code: "Series.PointsList.BowlerNotFound",
        description: "The selected bowler does not exist.");

    public static readonly Error PointsRequired = Error.Validation(
        code: "Series.PointsList.PointsRequired",
        description: "Enter the bowler's points, above zero.");

    public static Error PointsTournamentNotFound => PointsTournament(
        "Series.PointsList.TournamentNotFound", "The selected points tournament does not exist.");

    public static Error PointsTournamentNotInSeason => PointsTournament(
        "Series.PointsList.TournamentNotInSeason", "The points tournament must be in the Series' season.");

    public static Error PointsTournamentNotStatsEligible => PointsTournament(
        "Series.PointsList.TournamentNotStatsEligible", "The points tournament must count toward season stats.");

    public static Error PointsTournamentCancelled => PointsTournament(
        "Series.PointsList.TournamentCancelled", "The points tournament is cancelled.");

    public static Error PointsTournamentBeforeLastQualifying => PointsTournament(
        "Series.PointsList.TournamentBeforeLastQualifying",
        "The points tournament cannot end before the last Qualifying tournament ends.");

    public static Error PointsTournamentNotBeforeFinals => PointsTournament(
        "Series.PointsList.TournamentNotBeforeFinals",
        "The points tournament must end before the first Survivor or Placement tournament starts.");

    public static readonly Error PointsTournamentClosed = Error.Conflict(
        code: "Series.PointsList.TournamentClosed",
        description: "The points tournament can no longer change: a later tournament is official.");

    public static readonly Error PointsListConfirmationRequired = Error.Conflict(
        code: "Series.PointsList.ConfirmationRequired",
        description: "The point list is official. Changing its date resets it to Computed, and visitors stop seeing it. Confirm to continue.",
        metadata: new Dictionary<string, object> { { SeriesErrors.PropertyKey, SeriesFieldNames.PointsListConfirmation } });

    private static Error PointsTournament(string code, string description) => Error.Validation(
        code: code,
        description: description,
        metadata: new Dictionary<string, object> { { SeriesErrors.PropertyKey, "Series.PointsListTournamentId" } });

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

    public static readonly Error PointsListOverrideExists = Error.Conflict(
        code: "Series.PointsList.OverrideExists",
        description: "This bowler already has an override on the point list. Remove it first.");

    public static readonly Error BowlerNotOnPointsList = Error.Conflict(
        code: "Series.PointsList.BowlerNotOnList",
        description: "The bowler does not hold a filled slot on the point list.");

    public static readonly Error OverrideReasonRequired = Error.Validation(
        code: "Series.Override.Reason.Required",
        description: "A reason is required.");

    public static Error OverrideReasonTooLong(int maxLength) => Error.Validation(
        code: "Series.Override.Reason.TooLong",
        description: $"The reason must be {maxLength} characters or fewer.");

    public static Error ConfirmationRequired(
        IReadOnlyCollection<int> officialOrders,
        IReadOnlyList<string>? alsoCleared = null,
        PointsListReset pointsList = PointsListReset.NotAffected)
    {
        var includesPointsList = pointsList == PointsListReset.Included;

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

    /// <summary>A pick of a bowler who can never be chosen (deceased). Neutral wording: the reason is not shown.</summary>
    public static readonly Error BowlerNotSelectable = Error.Validation(
        code: "Series.Bowler.NotSelectable",
        description: "This bowler cannot be chosen.");
}