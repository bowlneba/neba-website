using ErrorOr;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// Why a tax profile action was refused.
/// </summary>
internal static class TinProfileErrors
{
    public static readonly Error NoSsn = Conflict("NoSsn", "No SSN is on file. Add it in the Software.");

    public static readonly Error CheckPending = Conflict("CheckPending", "A check is already waiting for an answer.");

    public static readonly Error AlreadyVerified = Conflict("AlreadyVerified", "This name and SSN are already verified.");

    public static readonly Error NotFailed = Conflict("NotFailed", "Only a failed match can be verified manually. Reload and try again.");

    public static readonly Error NotReturnable = Conflict("NotReturnable", "This bowler cannot be returned to the Software.");

    public static readonly Error NoSoftwareRecord = Conflict("NoSoftwareRecord", "This bowler has no record in the Software.");

    public static readonly Error ConcurrentChange = Conflict("ConcurrentChange", "The record changed since it was opened. Reload and try again.");

    public static readonly Error Busy = Conflict("Busy", "The record is being updated. Try again shortly.");

    public static readonly Error NoCredit = Conflict("NoCredit", "TaxBandits refused the request for lack of credit. Add credit and try again.");

    public static readonly Error RateLimited = Conflict("RateLimited", "TaxBandits is limiting requests. Try again shortly.");

    public static readonly Error ServiceUnavailable = Conflict("ServiceUnavailable", "TaxBandits could not be reached. Nothing was sent.");

    public static readonly Error SubmissionRejected = Conflict("SubmissionRejected", "TaxBandits refused the request. Nothing was checked.");

    public static readonly Error RecentCodeRequired = Error.Forbidden(
        "TaxReporting.TinProfile.RecentCodeRequired", "This action needs a recent two-factor code.");

    public static readonly Error NameUnchanged = Error.Validation("TaxReporting.TinProfile.NameUnchanged", "The name is unchanged.");

    public static readonly Error ReasonRequired = Error.Validation("TaxReporting.TinProfile.ReasonRequired", "A reason is required.");

    public static readonly Error ReasonTooLong = Error.Validation("TaxReporting.TinProfile.ReasonTooLong", "The reason is too long.");

    public static Error NoTriesLeft(DateTimeOffset canTryAgainAtUtc)
        => Error.Conflict(
            "TaxReporting.TinProfile.NoTriesLeft",
            "No tries are left for this SSN yet.",
            new Dictionary<string, object> { ["CanTryAgainAtUtc"] = canTryAgainAtUtc });

    private static Error Conflict(string name, string description)
        => Error.Conflict($"TaxReporting.TinProfile.{name}", description);
}