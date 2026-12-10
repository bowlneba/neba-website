using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYear;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

/// <summary>Text for the 1099 Earnings page. Unknown API values fall back to the raw string.</summary>
internal static class TaxEarningsDisplay
{
    public const int FirstYear = 2000;
    public const int LastYear = 2100;

    public static IReadOnlyList<string> Filters { get; } =
    [
        YearlyEarningsFilterValues.All, YearlyEarningsFilterValues.AtOrOver,
        YearlyEarningsFilterValues.AtOrOverNoSsn, YearlyEarningsFilterValues.LeftOut,
    ];

    public static bool IsTaxYear(int year) => year is >= FirstYear and <= LastYear;

    /// <summary>Always cents: "$2,000.00".</summary>
    public static string Money(decimal amount) => amount.ToString("C2", DisplayCulture.English);

    public static string Date(DateOnly date) => date.ToString("MMM d, yyyy", DisplayCulture.English);

    public static string Number(int value) => value.ToString("N0", DisplayCulture.English);

    public static string YearText(int year) => year.ToString(CultureInfo.InvariantCulture);

    /// <summary>The header line under the title, or null while the figures load.</summary>
    public static string? HeaderText(int year, TaxYearDetailResponse? summary, EarningsLoadState state)
    {
        if (state == EarningsLoadState.Failed)
        {
            return "The figures for " + YearText(year) + " did not load.";
        }

        if (summary is null)
        {
            return null;
        }

        if (summary.ThresholdAmount is not { } threshold)
        {
            return "No threshold set for " + YearText(year);
        }

        return "bowler".ToQuantity(summary.AtOrOverCount, "N0", DisplayCulture.English)
            + " at or over the " + Money(threshold) + " threshold, "
            + Number(summary.AtOrOverWithoutSsnCount) + " with no SSN on file";
    }

    public static string FilterLabel(string filter, TaxYearDetailResponse? summary)
    {
        var name = filter switch
        {
            YearlyEarningsFilterValues.All => "All with earnings",
            YearlyEarningsFilterValues.AtOrOver => "At or over threshold",
            YearlyEarningsFilterValues.AtOrOverNoSsn => "At or over, no SSN",
            YearlyEarningsFilterValues.LeftOut => "Left out",
            _ => filter,
        };

        int? count = summary is null
            ? null
            : filter switch
            {
                YearlyEarningsFilterValues.All => summary.EarnerCount,
                YearlyEarningsFilterValues.AtOrOver => summary.AtOrOverCount,
                YearlyEarningsFilterValues.AtOrOverNoSsn => summary.AtOrOverWithoutSsnCount,
                YearlyEarningsFilterValues.LeftOut => summary.LeftOutCount,
                _ => null,
            };

        return count is { } value ? name + " (" + Number(value) + ")" : name;
    }

    public static string EmptyText(string filter, int year, bool hasNoThreshold)
        => filter switch
        {
            YearlyEarningsFilterValues.AtOrOver => hasNoThreshold
                ? "No threshold set for this year, so no bowler is over it."
                : "No bowler is at or over the threshold.",
            YearlyEarningsFilterValues.AtOrOverNoSsn => "Every bowler at or over the threshold has an SSN on file.",
            YearlyEarningsFilterValues.LeftOut => "No bowler with earnings is left out.",
            _ => "No bowler has earnings in " + YearText(year) + " yet.",
        };

    public static string LeftOutLabel(string reason)
        => reason switch
        {
            LeftOutReasonValues.Deceased => "Left out: deceased",
            LeftOutReasonValues.OutsideUnitedStates => "Left out: address outside the US",
            _ => "Left out: " + reason,
        };

    // The API sends SkippedResultReason names; the contracts hold no constants for them.
    public static string SkippedReasonLabel(string reason)
        => reason switch
        {
            "UnmappedBowler" => "No website bowler",
            "DuplicateRows" => "Duplicate rows",
            "CannotBePlaced" => "No place to record",
            "Rejected" => "Refused by the tournament",
            _ => reason,
        };

    // The API sends PayoutStep names.
    public static string StepLabel(string step)
        => step switch
        {
            "Placement" => "Placement Round",
            "Finale" => "Finale",
            _ => step,
        };

    public static bool IsWarning(ReadinessCheckResponse check)
        => string.Equals(check.Severity, ReadinessSeverityValues.Warning, StringComparison.Ordinal);

    /// <summary>Checks that block filing. An unknown severity counts as blocking.</summary>
    public static int BlockingCount(TaxYearReadinessResponse readiness)
        => readiness.Checks.Count(check => !IsWarning(check));

    /// <summary>One line under a check, or null when the detail says nothing to show.</summary>
    public static string? DetailText(string kind, ReadinessDetailResponse detail)
        => kind switch
        {
            ReadinessCheckKindValues.TournamentNotFinished => detail.Date is { } ends ? "Ends " + Date(ends) : null,
            ReadinessCheckKindValues.ResultsNotRecorded => detail.Date is { } ended ? "Ended " + Date(ended) : null,
            ReadinessCheckKindValues.SkippedResultRows => SkippedRowText(detail),
            _ => JoinParts(detail.Step is { } step ? StepLabel(step) : null, detail.Date is { } date ? Date(date) : null),
        };

    /// <summary>
    /// The index of the row the threshold line goes before, or null. Only on "All with earnings" with a threshold;
    /// compares Total (not IsAtOrOverThreshold) so a left-out bowler with a high total stays above it. A boundary that
    /// falls between two pages draws no line.
    /// </summary>
    public static int? ThresholdLineBefore(
        IReadOnlyList<YearlyEarningsListItemResponse> rows, string filter, decimal? threshold)
    {
        if (!string.Equals(filter, YearlyEarningsFilterValues.All, StringComparison.Ordinal) || threshold is not { } amount)
        {
            return null;
        }

        for (var index = 1; index < rows.Count; index++)
        {
            if (rows[index - 1].Total >= amount && rows[index].Total < amount)
            {
                return index;
            }
        }

        return null;
    }

    private static string SkippedRowText(ReadinessDetailResponse detail)
    {
        var who = detail.BowlerName
            ?? (detail.LegacyBowlerId is { } id ? "Software bowler " + id.ToString(CultureInfo.InvariantCulture) : "Unknown bowler");

        List<string> parts = [];

        if (detail.Reason is { } reason)
        {
            parts.Add(SkippedReasonLabel(reason));
        }

        if (detail.RowCount is { } rows)
        {
            parts.Add("row".ToQuantity(rows, "N0", DisplayCulture.English));
        }

        if (detail.Amount is { } amount)
        {
            parts.Add(Money(amount));
        }

        return parts.Count == 0 ? who : who + ": " + string.Join(", ", parts);
    }

    private static string? JoinParts(params string?[] parts)
    {
        var shown = parts.Where(part => part is not null).ToArray();
        return shown.Length == 0 ? null : string.Join(", ", shown);
    }
}
