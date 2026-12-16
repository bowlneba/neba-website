using ErrorOr;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxProfile;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.TinMatching;

/// <summary>Text for TIN matching. An unknown status or field falls back to the raw value.</summary>
internal static class TinMatchingDisplay
{
    public const int MaxTries = TinTries.Max;

    public static string StatusLabel(string status)
        => status switch
        {
            TinStatusValues.NoSsn => "No SSN",
            TinStatusValues.Unverified => "Unverified",
            TinStatusValues.Pending => "Pending",
            TinStatusValues.Verified => "Verified",
            TinStatusValues.ManuallyVerified => "Manually verified",
            TinStatusValues.Failed => "Failed",
            _ => status,
        };

    public static string? PillClass(string status)
        => status switch
        {
            TinStatusValues.Verified or TinStatusValues.ManuallyVerified => "mgmt-pill-good",
            TinStatusValues.Failed or TinStatusValues.NoSsn => "mgmt-pill-bad",
            TinStatusValues.Pending => "mgmt-pill-warn",
            _ => null,
        };

    public static string FieldLabel(string field)
        => field switch
        {
            OwnedFieldValues.FirstName => "First name",
            OwnedFieldValues.MiddleName => "Middle name",
            OwnedFieldValues.LastName => "Last name",
            OwnedFieldValues.Suffix => "Suffix",
            OwnedFieldValues.Ssn => "SSN",
            _ => field,
        };

    public static string ActionLabel(string action)
        => action switch
        {
            TaxProfileActionValues.ManuallyVerified => "Verified manually",
            TaxProfileActionValues.LegalNameChanged => "Legal name changed",
            TaxProfileActionValues.NicknameChanged => "Nickname changed",
            TaxProfileActionValues.ReturnedToSoftware => "Returned to the Software",
            _ => action,
        };

    // Never shows a raw code.
    public static string CheckCodeText(string code)
        => code switch
        {
            TinCheckCodeValues.NoCredit => "TaxBandits refused the last check for lack of credit. Add credit, then check again.",
            TinCheckCodeValues.RateLimited => "TaxBandits was limiting requests. Try again shortly.",
            TinCheckCodeValues.ServiceUnavailable => "TaxBandits could not be reached. Nothing was sent.",
            TinCheckCodeValues.SubmissionRejected => "TaxBandits refused the request. Nothing was checked.",
            TinCheckCodeValues.NameNotSendable => "TaxBandits cannot take this name (some of its characters, or more than 40). Nothing was sent. Verify it manually.",
            TinCheckCodeValues.Canceled => "TaxBandits canceled the check. No try was used.",
            TinCheckCodeValues.NotReceived => "TaxBandits never received the request. No try was used.",
            TinCheckCodeValues.UnknownStatus => "TaxBandits sent an answer the website does not know. The check is still pending. Email website@bowlneba.com.",
            TinCheckCodeValues.Overdue => "No answer after 24 hours. The website keeps asking. Email website@bowlneba.com if this stays.",
            _ => "The last check did not finish.",
        };

    public static (string Message, NotifySeverity Severity) Result(string status)
        => status switch
        {
            TinStatusValues.Verified => ("TaxBandits matched the name and SSN. Verified.", NotifySeverity.Success),
            TinStatusValues.Failed => ("The check failed. See the record.", NotifySeverity.Warning),
            TinStatusValues.Pending => ("Sent to TaxBandits. No answer yet.", NotifySeverity.Info),
            _ => ("The check did not finish. See the record.", NotifySeverity.Warning),
        };

    // Any other failure may have reached the API, and its description can hold raw exception text.
    public static string ErrorText(Error error)
    {
        if (error.IsPermissionRefusal)
        {
            return "You don't have permission to do that.";
        }

        var canShow = error.Type is ErrorType.Conflict or ErrorType.Validation || error.IsTooManyRequests;

        return canShow ? error.Description : "It may or may not have gone through. Reload to check.";
    }

    public static string LegalName(TaxProfileResponse profile)
    {
        var name = profile.LastName + ", " + profile.FirstName;

        if (!string.IsNullOrWhiteSpace(profile.MiddleName))
        {
            name += " " + profile.MiddleName;
        }

        return string.IsNullOrWhiteSpace(profile.Suffix) ? name : name + ", " + profile.Suffix;
    }

    public static string When(DateTimeOffset local) => local.ToString("MMM d, yyyy h:mm tt", DisplayCulture.English);
}