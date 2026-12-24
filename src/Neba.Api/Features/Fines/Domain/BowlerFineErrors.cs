using System.Globalization;

using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Fines.Domain;

internal static class BowlerFineErrors
{
    public static Error NotFound(BowlerFineId id)
        => Error.NotFound(
            "BowlerFine.NotFound",
            "The fine was not found.",
            new Dictionary<string, object> { { "BowlerFineId", id.ToString() } });

    public static Error TournamentNotFound(TournamentId id)
        => Error.NotFound(
            "BowlerFine.Tournament.NotFound",
            "The tournament was not found.",
            new Dictionary<string, object> { { "TournamentId", id.ToString() } });

    public static Error TemplateNotFound
        => Error.Validation(
            "BowlerFine.Template.NotFound",
            "This fine is no longer in the list.");

    public static Error BowlerNotSelectable
        => Error.Validation(
            "BowlerFine.Bowler.NotSelectable",
            "This bowler cannot be chosen.");

    public static Error PaidTournamentNotFound
        => Error.Validation(
            "BowlerFine.PaidTournament.NotFound",
            "The tournament it was paid at was not found.");

    public static Error AmountInvalid
        => Error.Validation(
            "BowlerFine.Amount.Invalid",
            "The amount must be above $0, in whole cents, and at most $9,999.99.");

    public static Error SquadNotInTournament
        => Error.Validation(
            "BowlerFine.Squad.NotInTournament",
            "This squad is not in the tournament.");

    public static Error SquadNeedsTournament
        => Error.Validation(
            "BowlerFine.Squad.NeedsTournament",
            "A squad needs its tournament.");

    public static Error PaidInFuture
        => Error.Validation(
            "BowlerFine.PaidOn.InFuture",
            "The date paid cannot be in the future.");

    public static Error PaidBeforeGiven(DateOnly start)
        => Error.Validation(
            "BowlerFine.PaidOn.BeforeGiven",
            string.Create(
                CultureInfo.InvariantCulture,
                $"The date paid cannot be before the tournament where the fine was given, which started {start:MMMM d, yyyy}."));

    public static Error PaidOutsideTournament(DateOnly start, DateOnly end)
        => Error.Validation(
            "BowlerFine.PaidOn.OutsideTournament",
            string.Create(
                CultureInfo.InvariantCulture,
                $"The date paid must be during the tournament, {start:MMMM d} to {end:MMMM d, yyyy}."));

    public static Error WaiveReasonRequired
        => Error.Validation(
            "BowlerFine.WaiveReason.Required",
            "A reason is required.");

    public static Error TemplateRetired
        => Error.Conflict(
            "BowlerFine.Template.Retired",
            "This fine is retired and cannot be given.");

    public static Error TournamentCancelled
        => Error.Conflict(
            "BowlerFine.Tournament.Cancelled",
            "A cancelled tournament takes no fines or payments.");

    public static Error TournamentNotStarted
        => Error.Conflict(
            "BowlerFine.Tournament.NotStarted",
            "The tournament has not started.");

    public static Error TournamentComplete
        => Error.Conflict(
            "BowlerFine.Tournament.Complete",
            "The tournament is complete, so its payments cannot change.");

    public static Error NotUnpaid(FineStatus status)
        => Error.Conflict(
            "BowlerFine.NotUnpaid",
            status == FineStatus.Waived ? "This fine is already waived." : "This fine is already paid.");

    public static Error NotPaid
        => Error.Conflict(
            "BowlerFine.NotPaid",
            "This fine is not paid.");

    public static Error ConcurrentChange
        => Error.Conflict(
            "BowlerFine.ConcurrentChange",
            "Someone else changed this fine. Reload it and try again.");
}
