using System.Globalization;

using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Sponsors.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class TournamentErrors
{
    private const string TournamentIdKey = "TournamentId";

    private const string DateFormat = "yyyy-MM-dd";

    public static Error SkippedResultDuplicated(int legacyBowlerId)
        => Error.Validation(
            code: "Tournament.SkippedResult.Duplicated",
            description: "A tournament keeps one skipped result row per Software bowler.",
            metadata: new Dictionary<string, object> { { "LegacyBowlerId", legacyBowlerId } });

    public static Error TournamentNotFound(TournamentId id)
        => Error.NotFound(
            code: "Tournament.NotFound",
            description: "Tournament was not found.",
            metadata: new Dictionary<string, object>
            {
                { TournamentIdKey, id.ToString() }
            });

    public static Error InvalidTournamentDatesForSeason(DateOnly seasonStartDate, DateOnly seasonEndDate)
    {
        return Error.Validation(
            code: "Tournament.InvalidDatesForSeason",
            description: "Tournament dates must fall within the season dates.",
            metadata: new Dictionary<string, object>
            {
                { "SeasonStartDate", seasonStartDate.ToString(DateFormat, CultureInfo.InvariantCulture) },
                { "SeasonEndDate", seasonEndDate.ToString(DateFormat, CultureInfo.InvariantCulture) },
            });
    }

    public static Error SponsorAlreadyAdded(SponsorId sponsorId)
    {
        return Error.Conflict(
            code: "Tournament.SponsorAlreadyAdded",
            description: "The specified sponsor has already been added to this tournament.",
            metadata: new Dictionary<string, object>
            {
                { "SponsorId", sponsorId.ToString() }
            });
    }

    public static Error TitleSponsorAlreadyAdded(SponsorId titleSponsorId)
    {
        return Error.Conflict(
            code: "Tournament.TitleSponsorAlreadyAdded",
            description: "A title sponsor has already been added to this tournament.",
            metadata: new Dictionary<string, object>
            {
                { "TitleSponsorId", titleSponsorId.ToString() }
            });
    }

    public static Error LogoChangeDenied
        => Error.Forbidden("Tournament.Logo.ChangeDenied", "Your account is not allowed to change tournament logos.");

    public static Error LogoNotUploaded
        => Error.Validation("Tournament.Logo.NotUploaded", "Logo must be a file uploaded through the logo upload endpoint.");

    public static Error SideCutPriorityOutOfRange
        => Error.Validation("Tournament.SideCutPriorityOutOfRange", "Priority must be from 1 to 100.");

    public static Error SideCutRatioOutOfRange
        => Error.Validation("Tournament.SideCutRatioOutOfRange", "Ratio must be from 1 to 100.");

    public static Error SideCutsLocked
        => Error.Conflict("Tournament.SideCutsLocked", "Side cuts cannot change once a tournament is finished.");

    public static Error TournamentTypeLocked
        => Error.Conflict("Tournament.TournamentTypeLocked", "A finished tournament's type cannot change.");

    public static Error SideCutsBusy
        => Error.Conflict("Tournament.SideCutsBusy", "Someone else is changing this tournament's side cuts. Try again.");

    public static Error SideCutsNotAllowedForTeam
        => Error.Conflict("Tournament.SideCutsNotAllowedForTeam", "Team tournaments have no side cuts.");

    public static Error SideCutRepeated
        => Error.Validation("Tournament.SideCutRepeated", "A side cut is listed more than once.");

    public static Error CombinedSideCutRatiosDiffer
        => Error.Validation("Tournament.CombinedSideCutRatiosDiffer", "Side cuts with the same priority must have the same ratio.");

    public static Error SideCutUnknown
        => Error.Validation("Tournament.SideCutUnknown", "A side cut does not exist or is not active.");

    public static Error NameRequired
        => Error.Validation("Tournament.Name.Required", "Name must not be empty.");

    public static Error EndDateBeforeStartDate(DateOnly startDate, DateOnly endDate)
        => Error.Validation(
            code: "Tournament.EndDateBeforeStartDate",
            description: "End date must not be before start date.",
            metadata: new Dictionary<string, object>
            {
                { "StartDate", startDate.ToString(DateFormat, CultureInfo.InvariantCulture) },
                { "EndDate", endDate.ToString(DateFormat, CultureInfo.InvariantCulture) },
            });

    public static Error InvalidEntryFee(decimal entryFee)
        => Error.Validation(
            code: "Tournament.InvalidEntryFee",
            description: "Entry fee must not be negative.",
            metadata: new Dictionary<string, object>
            {
                { "EntryFee", entryFee }
            });

    public static Error InvalidNebaAddedMoney(decimal nebaAddedMoney)
        => Error.Validation(
            code: "Tournament.InvalidNebaAddedMoney",
            description: "NEBA added money must not be negative.",
            metadata: new Dictionary<string, object>
            {
                { "NebaAddedMoney", nebaAddedMoney }
            });

    public static Error NoSeasonForDates(DateOnly startDate, DateOnly endDate)
        => Error.Validation(
            code: "Tournament.NoSeasonForDates",
            description: "No season is configured that contains these tournament dates.",
            metadata: new Dictionary<string, object>
            {
                { "StartDate", startDate.ToString(DateFormat, CultureInfo.InvariantCulture) },
                { "EndDate", endDate.ToString(DateFormat, CultureInfo.InvariantCulture) },
            });

    public static Error OilPatternNotFound(OilPatternId id)
        => Error.Conflict(
            code: "Tournament.OilPatternNotFound",
            description: "The specified oil pattern was not found.",
            metadata: new Dictionary<string, object> { { "OilPatternId", id.Value } });

    public static Error OilPatternBusy
        => Error.Conflict(
            code: "Tournament.OilPatternBusy",
            description: "Someone else is changing this tournament's oil pattern. Try again.");

    public static Error BowlingCenterNotFound(CertificationNumber id)
        => Error.Conflict(
            code: "Tournament.BowlingCenterNotFound",
            description: "The specified bowling center was not found.",
            metadata: new Dictionary<string, object> { { "CertificationNumber", id.Value } });

    public static Error PreviousTournamentNotAllowed(TournamentType type)
        => Error.Validation(
            code: "Tournament.PreviousTournament.NotAllowed",
            description: $"A {type.Name} tournament cannot have a previous tournament.");

    public static Error PreviousTournamentIsSelf
        => Error.Validation(
            code: "Tournament.PreviousTournament.IsSelf",
            description: "A tournament cannot be its own previous tournament.");

    public static Error PreviousTournamentTypeMismatch(TournamentType previous, TournamentType current)
        => Error.Validation(
            code: "Tournament.PreviousTournament.TypeMismatch",
            description: $"The previous tournament is a {previous.Name} tournament; it must be a {current.Name} tournament.");

    public static Error PreviousTournamentNotBefore(DateOnly previousEnd, DateOnly start)
        => Error.Validation(
            code: "Tournament.PreviousTournament.NotBefore",
            description: $"The previous tournament ends on {previousEnd.ToString(DateFormat, CultureInfo.InvariantCulture)}; it must end before this tournament starts on {start.ToString(DateFormat, CultureInfo.InvariantCulture)}.");

    // Conflict, like BowlingCenterNotFound and OilPatternNotFound: a missing referenced id is state, not a bad shape.
    public static Error PreviousTournamentNotFound(TournamentId id)
        => Error.Conflict(
            code: "Tournament.PreviousTournament.NotFound",
            description: "The previous tournament was not found.",
            metadata: new Dictionary<string, object> { { "PreviousTournamentId", id.ToString() } });

    // Conflict: the input is valid, but another tournament already follows the chosen one.
    public static Error PreviousTournamentAlreadyUsed(TournamentId id)
        => Error.Conflict(
            code: "Tournament.PreviousTournament.AlreadyUsed",
            description: "Another tournament already uses this tournament as its previous tournament.",
            metadata: new Dictionary<string, object> { { "PreviousTournamentId", id.ToString() } });

    public static Error SponsorNotFound(SponsorId sponsorId)
        => Error.Conflict(
            code: "Tournament.SponsorNotFound",
            description: "The specified sponsor was not found.",
            metadata: new Dictionary<string, object>
            {
                { "SponsorId", sponsorId.ToString() }
            });

    public static Error SponsorNotAttached(SponsorId sponsorId)
        => Error.Conflict(
            code: "Tournament.SponsorNotAttached",
            description: "The specified sponsor is not attached to this tournament.",
            metadata: new Dictionary<string, object>
            {
                { "SponsorId", sponsorId.ToString() }
            });

    public static Error HasHistoricalRecords(TournamentId id)
        => Error.Conflict(
            code: "Tournament.HasHistoricalRecords",
            description: "This tournament has recorded championship, entry, result, or match play history and cannot be deleted.",
            metadata: new Dictionary<string, object>
            {
                { TournamentIdKey, id.ToString() }
            });

    public static Error HasFines(TournamentId id)
        => Error.Conflict(
            code: "Tournament.HasFines",
            description: "This tournament has fines given or paid at it and cannot be deleted.",
            metadata: new Dictionary<string, object>
            {
                { TournamentIdKey, id.ToString() }
            });

    public static Error HasSideFundWinners(TournamentId id)
        => Error.Conflict(
            code: "Tournament.HasSideFundWinners",
            description: "This tournament has side prize fund winners and cannot be deleted. Remove the winners or the fund first.",
            metadata: new Dictionary<string, object>
            {
                { TournamentIdKey, id.ToString() }
            });

    public static Error HasPaidRegistrations(TournamentId id)
        => Error.Conflict(
            code: "Tournament.HasPaidRegistrations",
            description: "This tournament has paid registrations and cannot be deleted.",
            metadata: new Dictionary<string, object>
            {
                { TournamentIdKey, id.ToString() }
            });

    public static Error IsSeriesStage(TournamentId id, string seriesName)
        => Error.Conflict(
            code: "Tournament.IsSeriesStage",
            description: $"This tournament is a Stage in the {seriesName} Series. Remove it from the Series before deleting it.",
            metadata: new Dictionary<string, object>
            {
                { TournamentIdKey, id.ToString() },
                { "SeriesName", seriesName }
            });

    public static Error SquadDateOutOfRange(DateTimeOffset bowlingDateTime, DateOnly startDate, DateOnly endDate)
        => Error.Validation(
            code: "Tournament.Squad.DateOutOfRange",
            description: $"Squad bowling date must fall between {startDate:d} and {endDate:d}.",
            metadata: new Dictionary<string, object>
            {
                { "BowlingDateTime", bowlingDateTime },
                { "StartDate", startDate },
                { "EndDate", endDate }
            });

    public static Error SquadBowlingDateTimeAlreadyUsed(DateTimeOffset bowlingDateTime)
        => Error.Conflict(
            code: "Tournament.Squad.DateTimeAlreadyUsed",
            description: "Another squad in this tournament already bowls at that date and time.",
            metadata: new Dictionary<string, object> { { "BowlingDateTime", bowlingDateTime } });

    public static Error SquadNotFound(SquadId squadId)
        => Error.NotFound(
            code: "Tournament.Squad.NotFound",
            description: $"Squad '{squadId}' was not found on this tournament.");

    public static Error NoSquadScoresToPrint(SquadId squadId)
        => Error.NotFound(
            code: "Tournament.Squad.NoScoresToPrint",
            description: $"Squad '{squadId}' has no scores to print.");

    public static Error GamesPerSquadOutOfRange
        => Error.Validation("Tournament.GamesPerSquadOutOfRange", "Games per squad must be at least 1.");

    public static Error SquadCutRatioOutOfRange
        => Error.Validation("Tournament.SquadCutRatioOutOfRange", "The squad cut ratio must be from 1 to 99.9.");

    public static Error FinalsRatioOutOfRange
        => Error.Validation("Tournament.FinalsRatioOutOfRange", "The finals ratio must be from 1 to 99.9.");

    public static Error CancelledHasNoReports
        => Error.Conflict("Tournament.CancelledHasNoReports", "This tournament was cancelled, so it has no reports.");

    public static Error NoEntriesYet
        => Error.Conflict("Tournament.NoEntriesYet", "No one has entered yet.");

    public static Error NoSquadCutRatio
        => Error.Conflict("Tournament.NoSquadCutRatio", "This tournament has no squad cut ratio on file.");

    public static Error FinalsReportsStartIn2026
        => Error.Conflict("Tournament.FinalsReportsStartIn2026", "Reports start with 2026 tournaments.");

    public static Error NoFinalsCutRule
        => Error.Conflict("Tournament.NoFinalsCutRule", "There is no cut rule for this type of tournament.");

    public static Error SquadsStillToScore
        => Error.Conflict("Tournament.SquadsStillToScore", "Every squad must be scored first.");

    public static Error ReportNotCompleted
        => Error.Conflict("Tournament.ReportNotCompleted", "The tournament must be completed first.");

    public static Error MatchPlayNotComeOver
        => Error.Conflict("Tournament.MatchPlayNotComeOver", "Match play has not come over.");

    public static Error ReportBeingSaved
        => Error.Conflict("Tournament.ReportBeingSaved", "This report is being saved. Try again.");

    public static Error FinalsReportNotFound
        => Error.NotFound("FinalsReport.NotFound", "There is no such report.");

    public static Error SavedFinalsReportNotFound
        => Error.NotFound("FinalsReport.NotFound", "There is no such saved report.");

    public static Error FinalsRoundNotFound
        => Error.Conflict("Tournament.FinalsRoundNotFound", "That round is not in these finals.");

    public static Error NoRecapSheetDetermined
        => Error.Conflict("Tournament.NoRecapSheetDetermined", "No sheet in this round is determined yet.");

    public static Error ChampionsFinalsRuleNotSet
        => Error.Conflict(
            "Tournament.ChampionsFinalsRuleNotSet", "The 2027 rule for the Tournament of Champions is not set.");

    public static Error TournamentAlreadyFinalized
        => Error.Conflict(
            code: "Tournament.AlreadyFinalized",
            description: "This tournament has already been completed, truncated, or cancelled.");

    public static Error TournamentNotFinalized
        => Error.Conflict(
            code: "Tournament.NotFinalized",
            description: "Results may only be recorded for a completed or truncated tournament.");

    public static Error ResultAlreadyRecorded(BowlerId bowlerId)
        => Error.Conflict(
            code: "Tournament.Result.AlreadyRecorded",
            description: "A result has already been recorded for this bowler.",
            metadata: new Dictionary<string, object>
            {
                { "BowlerId", bowlerId.ToString() }
            });
}