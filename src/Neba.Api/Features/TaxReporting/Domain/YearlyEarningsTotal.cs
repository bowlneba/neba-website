namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A bowler's earnings for a tax year, by part. A new part (credits, cups) is another property.</summary>
internal sealed record YearlyEarningsTotal(decimal TournamentPrizeMoney, decimal SeriesPayouts)
{
    public static YearlyEarningsTotal None { get; } = new(0m, 0m);

    public decimal Total
        => TournamentPrizeMoney + SeriesPayouts;
}
