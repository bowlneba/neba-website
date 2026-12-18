using ErrorOr;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The amounts on a return, by part.</summary>
internal sealed record ReturnAmounts
{
    // numeric(9,2)
    private const decimal Max = 9_999_999.99m;

    private ReturnAmounts()
    {
    }

    public decimal TournamentPrizeMoney { get; private init; }

    public decimal SeriesPayouts { get; private init; }

    public decimal Pay { get; private init; }

    public decimal Total { get; private init; }

    public static ErrorOr<ReturnAmounts> Create(YearlyEarningsTotal earnings)
    {
        ArgumentNullException.ThrowIfNull(earnings);

        return !IsWholeCents(earnings.TournamentPrizeMoney)
            || !IsWholeCents(earnings.SeriesPayouts)
            || !IsWholeCents(earnings.Pay)
            || earnings.Total <= 0
            || earnings.Total > Max
                ? TaxReturnErrors.AmountsInvalid
                : new ReturnAmounts
                {
                    TournamentPrizeMoney = earnings.TournamentPrizeMoney,
                    SeriesPayouts = earnings.SeriesPayouts,
                    Pay = earnings.Pay,
                    Total = earnings.Total,
                };
    }

    public override string ToString() => "[REDACTED]";

    private static bool IsWholeCents(decimal amount)
        => amount >= 0 && decimal.Round(amount, 2) == amount;
}