using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Refusals that need more than one aggregate to decide.</summary>
internal static class TaxFilingRequestErrors
{
    private const string Prefix = "TaxReporting.Filing.";

    public static readonly Error Busy = Conflict("Busy", "Another filing action is in progress. Try again.");
    public static readonly Error Running = Conflict("Running", "A prepare or send is still running.");
    public static readonly Error NotReady = Conflict("NotReady", "This year is not ready to file.");
    public static readonly Error TooEarly = Conflict("TooEarly", "Returns can be prepared from January 1 after the tax year.");
    public static readonly Error NotConfigured = Conflict("NotConfigured", "The payer details are not configured.");
    public static readonly Error NothingToPrepare = Conflict("NothingToPrepare", "There is no one to prepare.");
    public static readonly Error NoDrafts = Conflict("NoDrafts", "There are no drafts to send.");
    public static readonly Error OutOfDate = Conflict("OutOfDate", "A draft is out of date. Discard it and prepare again.");
    public static readonly Error CountDiffers = Conflict("CountDiffers", "The number of drafts has changed.");
    public static readonly Error NotConfirmed = Conflict("NotConfirmed", "TaxBandits did not confirm the delete. Try again.");
    public static readonly Error AlreadySent = Conflict("AlreadySent", "A draft was already sent from TaxBandits. It was not deleted.");
    public static readonly Error ConcurrentChange = Conflict("ConcurrentChange", "The record changed. Try again.");
    public static readonly Error MailNotYetAllowed = Conflict("MailNotYetAllowed", "TaxBandits cannot mail this yet. Try again later.");
    public static readonly Error MailNoCredit = Conflict("MailNoCredit", "Add TaxBandits credit and try again.");
    public static readonly Error MailNotSent = Conflict("MailNotSent", "The order was not placed. Try again.");

    public static Error UnknownBowler(BowlerId bowlerId)
        => Error.Validation(
            Prefix + "UnknownBowler",
            "A reason names a bowler who is not being prepared.",
            new Dictionary<string, object> { ["BowlerId"] = bowlerId.ToString() });

    private static Error Conflict(string name, string description)
        => Error.Conflict(Prefix + name, description);
}
