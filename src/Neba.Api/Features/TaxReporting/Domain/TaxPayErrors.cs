using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

internal static class TaxPayErrors
{
    private const string Prefix = "TaxPay.";

    public static readonly Error NotAuthorized = Error.Forbidden(
        Prefix + "NotAuthorized", "The person entering pay could not be identified.");

    public static readonly Error YearInvalid = Error.Validation(
        Prefix + "Year.Invalid", "The tax year is outside the supported range.");

    public static readonly Error AmountInvalid = Error.Validation(
        Prefix + "Amount.Invalid", "The amount must be above zero, in whole cents, and at most 9,999,999.99.");

    public static readonly Error AmountAlreadyExists = Error.Conflict(
        Prefix + "Amount.AlreadyExists", "This bowler already has an amount for the year. Reload and change it.");

    public static readonly Error AmountConcurrentChange = Error.Conflict(
        Prefix + "Amount.ConcurrentChange", "The amount changed or was removed. Reload and try again.");

    public static readonly Error YearWarningsNotAcknowledged = Error.Conflict(
        Prefix + "Year.WarningsNotAcknowledged",
        "The count is not final or an amount is marked. Confirm to mark the year complete.");

    public static readonly Error YearConcurrentChange = Error.Conflict(
        Prefix + "Year.ConcurrentChange", "The year changed. Reload and try again.");

    public static Error BowlerNotSelectable(BowlerId bowlerId)
        => Error.Validation(
            Prefix + "Bowler.NotSelectable",
            "This bowler cannot be chosen.",
            new Dictionary<string, object> { ["BowlerId"] = bowlerId.ToString() });
}
