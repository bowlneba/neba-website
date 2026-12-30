namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The reporting threshold for one tax year, used by the 1099-MISC and the 1099-NEC. Reference data seeded by migration; nothing edits it.</summary>
public sealed class TaxReportingThreshold
{
    /// <summary>The calendar year. The key.</summary>
    public int TaxYear { get; private init; }

    /// <summary>The amount at or over which a bowler's earnings are reportable.</summary>
    public decimal Amount { get; private init; }

    private TaxReportingThreshold()
    { }

    /// <summary>For tests and factories; rows come from the migration.</summary>
    internal static TaxReportingThreshold Create(int taxYear, decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(taxYear, Neba.Api.Features.TaxReporting.Domain.TaxYear.MinYear);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(taxYear, Neba.Api.Features.TaxReporting.Domain.TaxYear.MaxYear);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        return new TaxReportingThreshold { TaxYear = taxYear, Amount = amount };
    }

    /// <summary>Whether <paramref name="total"/> is at or over the threshold. YearlyEarningsReader copies this in SQL.</summary>
    public bool IsMetBy(decimal total)
        => total >= Amount;
}