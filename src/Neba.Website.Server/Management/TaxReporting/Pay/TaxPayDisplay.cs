using System.Globalization;
using System.Text.RegularExpressions;

using ErrorOr;

using Humanizer;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.TaxReporting.Pay;

/// <summary>Text and parsing for the Pay page. Unknown API values fall back to the raw string.</summary>
internal static partial class TaxPayDisplay
{
    public const decimal MaxAmount = TaxPayLimits.MaxAmount;

    public const string ChangedText = "This changed while you were working. The page was reloaded. Check it, then try again.";
    public const string NotSavedText = "It may or may not have gone through. Reload and check the list.";
    public const string NoPermissionText = "You do not have permission to do this.";

    private const NumberStyles AmountStyles = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite
        | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands;

    /// <summary>"Pay for work in 2026. Threshold $2,000.00." The threshold clause waits for the pay answer.</summary>
    public static string HeaderText(int year, TaxPayResponse? pay)
    {
        var start = "Pay for work in " + TaxEarningsDisplay.YearText(year) + ".";

        return pay switch
        {
            null => start,
            { Threshold: { } threshold } => start + " Threshold " + TaxEarningsDisplay.Money(threshold) + ".",
            _ => start + " No threshold set for " + TaxEarningsDisplay.YearText(year) + ".",
        };
    }

    public static string StatusLabel(bool isComplete) => isComplete ? "Complete" : "In progress";

    public static string StatusPillClass(bool isComplete) => isComplete ? "mgmt-pill-good" : "mgmt-pill-warn";

    public static string SourceLabel(string source)
        => source switch
        {
            TaxPayEntrySourceValues.SquadScores => "Squad scores",
            TaxPayEntrySourceValues.SoftwareCheckIns => "Software check-ins (paid)",
            _ => source,
        };

    /// <summary>Under a tournament's name in the count list.</summary>
    public static string GapLabel(string gap)
        => gap switch
        {
            TaxPayCountGapValues.Unfinished => "Not finished yet",
            TaxPayCountGapValues.NoResults => "No results yet",
            TaxPayCountGapValues.CountMissing => "Entry count missing",
            _ => gap,
        };

    /// <summary>The same text in the middle of the "Count not final" sentence.</summary>
    public static string GapNotice(string gap)
        => gap switch
        {
            TaxPayCountGapValues.Unfinished => "not finished yet",
            TaxPayCountGapValues.NoResults => "no results yet",
            TaxPayCountGapValues.CountMissing => "entry count missing",
            _ => gap,
        };

    public static string EndDate(DateOnly date) => date.ToString("MMM d", DisplayCulture.English);

    /// <summary>A dash for a Baker with no stored count.</summary>
    public static string Entries(int? entries) => entries is { } value ? TaxEarningsDisplay.Number(value) : "-";

    /// <summary>"1 entry", "1,236 entries".</summary>
    public static string EntryCount(int count) => "entry".ToQuantity(count, "N0", DisplayCulture.English);

    /// <summary>"Jan 9, 2:14 PM" in Eastern time; the year only when it is not the current one.</summary>
    public static string Stamp(DateTimeOffset utc, DateTimeOffset now)
    {
        var local = TaxFilingDisplay.EasternDateTime(utc);
        var format = local.Year == TaxFilingDisplay.EasternDateTime(now).Year ? "MMM d, h:mm tt" : "MMM d, yyyy, h:mm tt";

        return local.ToString(format, DisplayCulture.English);
    }

    /// <summary>"by Dana Reyes on Jan 10, 9:41 AM".</summary>
    public static string ByLine(string name, DateTimeOffset utc, DateTimeOffset now) => "by " + name + " on " + Stamp(utc, now);

    /// <summary>What goes in an amount box for a saved amount: "4800.00".</summary>
    public static string AmountText(decimal amount) => amount.ToString("F2", CultureInfo.InvariantCulture);

    /// <summary>The rate as typed, or null when it is empty, not a number, not above zero, or above the maximum.</summary>
    public static decimal? ParseRate(string? text)
        => TryParseNumber(text, out var value) && value is > 0m and <= MaxAmount ? value : null;

    /// <summary>Rate x entries, half up to the cent.</summary>
    public static decimal Suggested(decimal rate, int entries)
        => decimal.Round(rate * entries, 2, MidpointRounding.AwayFromZero);

    /// <summary>One rule for add, edit and starter rows: above 0, at most 9,999,999.99, whole cents.</summary>
    public static bool TryParseAmount(string? text, out decimal amount, out string? problem)
    {
        amount = 0m;

        if (!TryParseNumber(text, out var value) || value <= 0m)
        {
            problem = "Enter an amount above $0.00.";
            return false;
        }

        if (value > MaxAmount)
        {
            problem = "The most you can enter is " + TaxEarningsDisplay.Money(MaxAmount) + ".";
            return false;
        }

        if (decimal.Round(value, 2) != value)
        {
            problem = "Use whole cents, like 25.00.";
            return false;
        }

        amount = value;
        problem = null;
        return true;
    }

    // AllowThousands takes a comma anywhere, so "12,5" would read as 125.
    private static bool TryParseNumber(string? text, out decimal value)
    {
        value = 0m;

        return text is not null
            && (!text.Contains(',', StringComparison.Ordinal) || GroupedNumber().IsMatch(text))
            && decimal.TryParse(text, AmountStyles, CultureInfo.InvariantCulture, out value);
    }

    [GeneratedRegex(@"^\s*[0-9]{1,3}(,[0-9]{3})+(\.[0-9]*)?\s*$", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex GroupedNumber();

    /// <summary>Same meaning as the API's "sent": filed or accepted.</summary>
    public static bool IsSent(string? returnStatus)
        => returnStatus is TaxReturnStatusValues.Filed or TaxReturnStatusValues.Accepted;

    public static string CountChangedText(int enteredWith, int? now)
        => now is { } total
            ? "Entered with " + EntryCount(enteredWith) + "; now " + TaxEarningsDisplay.Number(total) + ". Save again to confirm."
            : "Entered with " + EntryCount(enteredWith) + ". Save again to confirm.";

    public static string BelowThresholdText(decimal threshold) => "Below " + TaxEarningsDisplay.Money(threshold) + ": no 1099-NEC";

    /// <summary>Text for a failed write. On a 409 the page also reloads both reads.</summary>
    public static string ErrorText(Error error)
        => error.Type switch
        {
            ErrorType.Validation => error.Description,
            ErrorType.NotFound => "That bowler was not found.",
            ErrorType.Conflict => ChangedText,
            _ when error.IsPermissionRefusal => NoPermissionText,
            _ when error.IsTooManyRequests => error.Description,
            _ => NotSavedText,
        };
}