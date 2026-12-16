using ErrorOr;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Why a tax return action was refused.</summary>
internal static class TaxReturnErrors
{
    private const string Prefix = "TaxReporting.TaxReturn.";

    public static readonly Error NotDraft = Conflict("NotDraft", "Only a draft that was never sent can be discarded.");

    public static readonly Error NotSent = Conflict("NotSent", "This return has not been sent.");

    public static readonly Error NotEmailDelivery = Conflict("NotEmailDelivery", "This bowler's copy already goes by mail.");

    public static readonly Error Consented = Conflict("Consented", "This bowler agreed to get their copy online.");

    public static readonly Error MailAlreadyOrdered = Conflict("MailAlreadyOrdered", "A mailed copy is already ordered.");

    public static readonly Error MailResultUnknown = Conflict(
        "MailResultUnknown", "A mail order was sent and its result is not known yet.");

    public static readonly Error NotFlagged = Conflict("NotFlagged", "This return is not marked for correction.");

    public static readonly Error NoVendorRecord = Conflict("NoVendorRecord", "TaxBandits holds no record for this return.");

    public static readonly Error FilingMismatch = Conflict("FilingMismatch", "This action does not apply to this return.");

    public static readonly Error AddressReasonRequired = Validation(
        "AddressReasonRequired", "A reason is required for an address that is not verified.");

    public static readonly Error AddressReasonNotWanted = Validation(
        "AddressReasonNotWanted", "This address is verified and takes no reason.");

    public static readonly Error AddressReasonTooLong = Validation("AddressReasonTooLong", "The reason is too long.");

    public static readonly Error EmailRequired = Validation("EmailRequired", "Email delivery needs an email address.");

    public static readonly Error NameRequired = Validation("NameRequired", "A first and last name are required.");

    public static readonly Error NameTooLong = Validation("NameTooLong", "A first or last name is too long.");

    public static readonly Error SuffixUnknown = Validation("SuffixUnknown", "The name suffix is not known.");

    public static readonly Error AddressRequired = Validation("AddressRequired", "A complete United States address is required.");

    public static readonly Error AddressTooLong = Validation("AddressTooLong", "The street or city is too long.");

    public static readonly Error AmountsInvalid = Validation(
        "AmountsInvalid", "The amounts must be whole cents, not negative, and total more than zero.");

    public static Error NotFound(TaxReturnId id)
        => Error.NotFound(
            Prefix + "NotFound",
            "The tax return was not found.",
            new Dictionary<string, object> { ["TaxReturnId"] = id.ToString() });

    public static Error InvalidTransition(TaxReturnStatus from)
        => Error.Conflict(
            Prefix + "InvalidTransition",
            "The return's status does not allow this.",
            new Dictionary<string, object> { ["Status"] = from.Name });

    private static Error Conflict(string name, string description)
        => Error.Conflict(Prefix + name, description);

    private static Error Validation(string name, string description)
        => Error.Validation(Prefix + name, description);
}
