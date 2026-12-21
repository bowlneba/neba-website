using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetFilingReview;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Server.Management.TaxReporting.Filing;

/// <summary>Text for the 1099 Filing page. Unknown API values fall back to the raw string.</summary>
internal static class TaxFilingDisplay
{
    private static readonly TimeZoneInfo Eastern = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    public static DateOnly EasternDate(DateTimeOffset utc)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(utc, Eastern).DateTime);

    /// <summary>Eastern wall-clock time, for stamps with a time of day.</summary>
    public static DateTime EasternDateTime(DateTimeOffset utc) => TimeZoneInfo.ConvertTime(utc, Eastern).DateTime;

    /// <summary>January to April opens on the year just ended.</summary>
    public static int DefaultYear(DateTimeOffset utcNow)
    {
        var today = EasternDate(utcNow);
        return today.Month <= 4 ? today.Year - 1 : today.Year;
    }

    public static string ShortDate(DateTimeOffset utc) => EasternDate(utc).ToString("MMM d", DisplayCulture.English);

    public static string FormName(string form)
        => form switch
        {
            TaxFormValues.Misc1099 => "1099-MISC",
            TaxFormValues.Nec1099 => "1099-NEC",
            _ => form,
        };

    public static bool IsNec(string form) => string.Equals(form, TaxFormValues.Nec1099, StringComparison.Ordinal);

    /// <summary>The amount column's header: NEC pay is the whole total.</summary>
    public static string AmountHeader(string form) => IsNec(form) ? "Pay" : "Total";

    /// <summary>The amount a changed return would report now.</summary>
    public static decimal? CurrentAmount(string form, FilingReturnResponse row)
        => IsNec(form) ? row.CurrentPay : row.CurrentTotalAmount;

    /// <summary>"3 1099-NEC returns".</summary>
    public static string Returns(int count, string form)
        => TaxEarningsDisplay.Number(count) + " " + FormName(form) + " " + "return".ToQuantity(count, ShowQuantityAs.None);

    public static string Returns(int count) => "return".ToQuantity(count, "N0", DisplayCulture.English);

    public static string Drafts(int count) => "draft".ToQuantity(count, "N0", DisplayCulture.English);

    public static string StatusLabel(string status)
        => status switch
        {
            TaxReturnStatusValues.Preparing => "Being prepared",
            TaxReturnStatusValues.Prepared => "Prepared",
            TaxReturnStatusValues.Filing => "Checking with TaxBandits",
            TaxReturnStatusValues.Filed => "Filed",
            TaxReturnStatusValues.Accepted => "Accepted",
            TaxReturnStatusValues.Rejected => "Rejected",
            TaxReturnStatusValues.Error => "Error",
            TaxReturnStatusValues.Discarded => "Discarded",
            _ => status,
        };

    public static string? StatusPillClass(string status)
        => status switch
        {
            TaxReturnStatusValues.Accepted => "mgmt-pill-good",
            TaxReturnStatusValues.Rejected or TaxReturnStatusValues.Error => "mgmt-pill-bad",
            TaxReturnStatusValues.Filing or TaxReturnStatusValues.Preparing => "mgmt-pill-warn",
            _ => null,
        };

    public static bool IsFailed(string status)
        => status is TaxReturnStatusValues.Rejected or TaxReturnStatusValues.Error;

    public static string BlockReason(string reason)
        => reason switch
        {
            FilingBlockReasonValues.NoSsn => "No SSN on file",
            FilingBlockReasonValues.TinNotVerified => "SSN is not verified",
            FilingBlockReasonValues.NoAddress => "No mailing address",
            FilingBlockReasonValues.NameTooLong => "A first or last name is over 20 characters",
            FilingBlockReasonValues.NameNotSendable => "The name has characters TaxBandits does not take",
            FilingBlockReasonValues.AddressTooLong => "The street or city is too long",
            FilingBlockReasonValues.SharedSsn => "SSN is shared with another bowler",
            _ => reason,
        };

    /// <summary>Address problems are fixed under Addresses; the rest on the tax record.</summary>
    public static bool IsAddressReason(string reason)
        => reason is FilingBlockReasonValues.NoAddress or FilingBlockReasonValues.AddressTooLong;

    public static string LeftOutReason(string reason)
        => reason switch
        {
            LeftOutReasonValues.Deceased => "Deceased",
            LeftOutReasonValues.OutsideUnitedStates => "Address outside the US",
            _ => reason,
        };

    public static string StaleReason(string form, string reason, decimal? currentAmount)
        => reason switch
        {
            StaleDraftReasonValues.Amount => (IsNec(form) ? "Pay changed" : "Amount changed")
                + (currentAmount is { } total ? ": now " + TaxEarningsDisplay.Money(total) : string.Empty),
            StaleDraftReasonValues.Name => "Name changed",
            StaleDraftReasonValues.Email => "Email changed",
            StaleDraftReasonValues.Address => "Address changed",
            StaleDraftReasonValues.Ssn => "SSN changed",
            StaleDraftReasonValues.NoLongerEligible => "Can no longer be filed",
            _ => reason,
        };

    public static string MailingCheck(string check)
        => check switch
        {
            MailingCheckValues.Verified => "Address checked",
            MailingCheckValues.Unverified => "Address not checked",
            MailingCheckValues.CannotBeVerified => "Address can't be verified",
            MailingCheckValues.Missing => "No address",
            _ => check,
        };

    /// <summary>Why a filing action failed. <paramref name="kind"/> is a <see cref="TaxFilingKindValues"/> value.</summary>
    public static string FailureText(string? code, string kind)
    {
        var isFile = kind == TaxFilingKindValues.File;

        return code switch
        {
            // Returns go in several calls, so some may have gone before the one that failed.
            TaxFilingFailureValues.NotSent => "TaxBandits could not be reached. "
                + (isFile ? "Some may already have been sent." : "Nothing was sent to the IRS.")
                + " Check the list, then try again.",
            TaxFilingFailureValues.NoCredit => isFile
                ? "TaxBandits credit ran out. Some may already have been sent. Add credit in TaxBandits, then file the drafts that are left."
                : "TaxBandits credit ran out. Add credit in TaxBandits, then try again.",
            TaxFilingFailureValues.RateLimited => "TaxBandits was limiting requests. Wait a few minutes, then try again.",
            TaxFilingFailureValues.Refused => "TaxBandits refused the request. Try again. If it keeps happening, email website@bowlneba.com.",
            TaxFilingFailureValues.ResultUnknown => "TaxBandits did not confirm every return. The website is checking what "
                + (isFile ? "was sent. Do not send again; " : "was created. ") + "you do not need to do anything.",
            TaxFilingFailureValues.TimedOut => "The action did not finish in time. Check the list before you try again.",
            TaxFilingFailureValues.NotAuthorized => "The action had no two-factor proof, so nothing was done. Try again.",
            TaxFilingFailureValues.OutOfDate => "A draft changed after you pressed File, so nothing was sent for it. Discard it and prepare again.",
            _ => "The action did not finish. Check the list before you try again.",
        };
    }

    private const string ZipOutsideStateCode = "R00-000185";

    /// <summary>Whether the refused field is fixed under Addresses.</summary>
    public static bool IsAddressField(string? field)
        => field?.ToUpperInvariant() is "ADDRESS1" or "ADDRESS2" or "CITY" or "PROVINCEORSTATE" or "ZIPCD" or "COUNTRY";

    /// <summary>What a rejected or errored return means and what to do.</summary>
    public static string ProblemText(FilingReturnResponse row)
    {
        var code = row.ErrorCode is null ? string.Empty : " (" + row.ErrorCode + ")";
        var field = FieldLabel(row.ErrorField);

        var what = field is null ? "the return" : "the " + field;

        // TaxBandits' code for a ZIP code outside the state's range.
        if (row.ErrorCode == ZipOutsideStateCode)
        {
            code += ": it must match the state";
        }

        return row.Status == TaxReturnStatusValues.Rejected
            ? "Rejected: the IRS did not accept " + what + code + ". Fix it, then prepare again."
            : "Error: TaxBandits refused " + what + code + ". Prepare again after fixing it.";
    }

    /// <summary>The line under a sent return's status.</summary>
    public static string SentDetail(string form, FilingReturnResponse row)
        => row switch
        {
            _ when IsFailed(row.Status) => ProblemText(row),
            { NeedsCorrection: true } => "Correct in TaxBandits: " + (IsNec(form) ? "pay changed" : "earnings changed")
                + (CurrentAmount(form, row) is { } total ? " to " + TaxEarningsDisplay.Money(total) : string.Empty),
            { Status: TaxReturnStatusValues.Filing } => "Sent; no answer yet",
            { MailOrderedAtUtc: { } ordered } => "Mail ordered " + ShortDate(ordered),
            { MailRequestedAtUtc: not null } => "Mail asked for; waiting for TaxBandits to confirm",
            { ConsentStatus: ConsentStatusValues.Consented } => "Consented online",
            { Delivery: DeliveryMethodValues.PostalOnly } => "Goes by mail",
            { Delivery: DeliveryMethodValues.PostalAndOnline } => "Goes by email and mail",
            { OnlineAccessStatus: OnlineAccessStatusValues.EmailSent } => "Email sent; waiting for consent",
            _ => "Email not sent yet",
        };

    // The names are the adapter's allow list; anything else reads as "the return".
    private static string? FieldLabel(string? field)
        => field?.ToUpperInvariant() switch
        {
            "TIN" or "TINTYPE" => "SSN",
            "FIRSTNM" => "first name",
            "MIDDLENM" => "middle name",
            "LASTNM" => "last name",
            "SUFFIX" => "suffix",
            "ADDRESS1" or "ADDRESS2" => "street",
            "CITY" => "city",
            "PROVINCEORSTATE" => "state",
            "ZIPCD" => "ZIP code",
            "COUNTRY" => "country",
            "EMAIL" => "email",
            _ => null,
        };
}