using System.Collections.Frozen;
using System.Text.RegularExpressions;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.TaxBandits;

/// <summary>
/// Turns TaxBandits' filing strings into our words. Anything unknown is not an answer.
/// </summary>
internal static partial class TaxBanditsFilingStatus
{
    public static VendorFilingStatus Filing(string? status)
        => Normalize(status) switch
        {
            "CREATED" => VendorFilingStatus.Draft,
            "TRANSMITTED" or "SENTTOAGENCY" => VendorFilingStatus.Transmitted,
            "ACCEPTED" => VendorFilingStatus.Accepted,
            "REJECTED" => VendorFilingStatus.Rejected,
            "DELETED" => VendorFilingStatus.Deleted,
            // ACCEPTEDWITHERRORS and YETTORETRANSMIT land here, so staff are told.
            _ => VendorFilingStatus.Unrecognized,
        };

    public static OnlineAccessStatus? OnlineAccess(string? status)
        => Normalize(status) switch
        {
            "CREATED" => OnlineAccessStatus.Created,
            // The vendor's docs spell it "RECIEVED".
            "ORDERRECIEVED" or "ORDERRECEIVED" or "ORDERCREATED" => OnlineAccessStatus.Ordered,
            "EMAILSENT" or "PDFVIEWED" => OnlineAccessStatus.EmailSent,
            _ => null,
        };

    public static MailingStatus? Mailing(string? status)
        => Normalize(status) switch
        {
            "CREATED" => MailingStatus.Created,
            "ORDERCREATED" or "ORDERRECEIVED" or "POSTALINITIATED" or "HANDEDOVERTOUSPS" or "MAILED" or "INTRANSIT"
                or "OUTFORDELIVERY" or "ASSUMEDDELIVERED" or "DELIVERED" or "REROUTED" or "INTERNATIONALEXIT"
                => MailingStatus.Initiated,
            _ => null,
        };

    public static ConsentStatus? Consent(string? status)
        => Normalize(status) switch
        {
            "CONSENTED" => ConsentStatus.Consented,
            "NOTYETCONSENTED" => ConsentStatus.NotYetConsented,
            _ => null,
        };

    public static string Distribution(DeliveryMethod delivery)
        => delivery switch
        {
            _ when delivery == DeliveryMethod.OnlineAccess => "ONLINE_ACCESS",
            _ when delivery == DeliveryMethod.PostalOnly => "POSTAL_ONLY",
            _ => "POSTAL_AND_ONLINE",
        };

    // The only field names kept. A shape check would let a person's name through.
    private static readonly FrozenSet<string> Fields = new[]
    {
        "TIN", "TINType", "FirstNm", "MiddleNm", "LastNm", "Suffix", "Address1", "Address2", "City",
        "ProvinceOrState", "ZipCd", "Country", "Email", "PayeeRef", "OtherIncome", "DistributionType", "PostalType",
        "BusinessId", "TaxYear", "SubmissionId", "RecordId",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>The vendor's code, if shaped like one, and its field, if on the list.</summary>
    public static FilerError? Error(WireError? error)
        => error is null ? null : new FilerError(Code(error.Id), Field(error.Name));

    public static string? Code(string? value)
        => value is not null && CodeShape().IsMatch(value) ? value : null;

    // TaxBandits may name a field under its parent ("Address.ZipCd"). Only the last part is checked and kept.
    private static string? Field(string? value)
        => value is not null && Fields.TryGetValue(value[(value.LastIndexOf('.', StringComparison.Ordinal) + 1)..], out var known) ? known : null;

    private static string Normalize(string? status)
        => new([.. (status ?? string.Empty).Where(c => c is not (' ' or '_')).Select(char.ToUpperInvariant)]);

    [GeneratedRegex(@"\A[A-Za-z][A-Za-z0-9_-]{0,39}\z")]
    private static partial Regex CodeShape();
}