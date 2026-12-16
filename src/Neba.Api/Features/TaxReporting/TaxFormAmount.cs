using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>What a tax form would report for one bowler.</summary>
internal sealed record TaxFormAmount(BowlerId BowlerId, Name Name, YearlyEarningsTotal Earnings, bool HasSsnOnFile)
{
    public decimal Amount
        => Earnings.Total;
}