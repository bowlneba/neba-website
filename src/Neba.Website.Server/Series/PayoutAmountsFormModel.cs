using System.Globalization;

using Neba.Api.Contracts.Series;

namespace Neba.Website.Server.Series;

internal static class PayoutAmountText
{
    private const decimal Max = 99_999.99m;
    private const NumberStyles Styles = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign
        | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;

    public static string Format(decimal? amount) => amount?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>Null when the text is blank or a valid amount.</summary>
    public static string? Error(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (!decimal.TryParse(text, Styles, CultureInfo.InvariantCulture, out var value) || value < 0 || value > Max)
        {
            return "Enter 0 to 99,999.99.";
        }

        return decimal.Round(value, 2) == value ? null : "Use at most two decimals.";
    }

    public static decimal? Parse(string text)
        => !string.IsNullOrWhiteSpace(text) && Error(text) is null
            ? decimal.Parse(text, Styles, CultureInfo.InvariantCulture)
            : null;
}

/// <summary>One payout line. A null BaseAmount means no prize amount is set.</summary>
public sealed class PayoutAmountRowModel
{
    /// <summary>The Series Position; for a finalist, the finishing position.</summary>
    public required int Position { get; init; }

    /// <summary>The payee.</summary>
    public required string BowlerName { get; init; }

    /// <summary>The prize amount, or null when not set.</summary>
    public decimal? PrizeAmount { get; init; }

    /// <summary>The amount the line starts from.</summary>
    public decimal? BaseAmount { get; init; }

    /// <summary>What is typed.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>The typed amount, or null when blank or invalid.</summary>
    public decimal? Amount => PayoutAmountText.Parse(Text);

    /// <summary>A line with a starting amount whose text is not an amount.</summary>
    public bool IsInvalid => BaseAmount is not null && Amount is null;

    /// <summary>The typed amount differs from the starting one.</summary>
    public bool IsChanged => BaseAmount is not null && Amount != BaseAmount;
}

/// <summary>The payout lines of a pop-up.</summary>
public sealed class PayoutAmountsFormModel
{
    /// <summary>The lines, in position order.</summary>
    public required IReadOnlyList<PayoutAmountRowModel> Rows { get; init; }

    /// <summary>Positions with nothing to start from.</summary>
    public IReadOnlyList<int> MissingPositions => [.. Rows.Where(r => r.BaseAmount is null).Select(r => r.Position)];

    /// <summary>The pop-up cannot be confirmed.</summary>
    public bool IsBlocked => Rows.Any(r => r.BaseAmount is null || r.IsInvalid);

    /// <summary>Some line is not an amount.</summary>
    public bool HasInvalid => Rows.Any(r => r.IsInvalid);

    /// <summary>Some line differs from its starting amount.</summary>
    public bool IsChanged => Rows.Any(r => r.IsChanged);

    /// <summary>The sum of the typed amounts.</summary>
    public decimal Total => Rows.Sum(r => r.Amount ?? 0);

    /// <summary>The sum of the prize amounts.</summary>
    public decimal PrizeTotal => Rows.Sum(r => r.PrizeAmount ?? 0);

    /// <summary>Only the amounts that differ; null when none do.</summary>
    public IReadOnlyList<SeriesPayoutAmountInput>? ChangedAmounts()
    {
        List<SeriesPayoutAmountInput> changed =
            [.. Rows.Where(r => r.IsChanged && r.Amount is not null)
                .Select(r => new SeriesPayoutAmountInput { Position = r.Position, Amount = r.Amount!.Value })];
        return changed.Count == 0 ? null : changed;
    }

    /// <summary>Lines that start from the prize amount (Mark official).</summary>
    public static PayoutAmountsFormModel FromPrizes(IEnumerable<PositionViewModel> positions)
        => From(positions, p => p.PrizeAmount);

    /// <summary>Lines that start from the saved payout (Edit payouts and the "cleared" lists).</summary>
    public static PayoutAmountsFormModel FromPaid(IEnumerable<PositionViewModel> positions)
        => From(positions, p => p.PaidAmount);

    /// <summary>Lines that start from the chosen amount.</summary>
    public static PayoutAmountsFormModel From(IEnumerable<PositionViewModel> positions, Func<PositionViewModel, decimal?> start)
        => new()
        {
            Rows = [.. positions.OrderBy(p => p.PayPosition).Select(p => new PayoutAmountRowModel
            {
                Position = p.PayPosition,
                BowlerName = p.BowlerName,
                PrizeAmount = p.PrizeAmount,
                BaseAmount = start(p),
                Text = PayoutAmountText.Format(start(p)),
            })],
        };
}
