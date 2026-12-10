using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

namespace Neba.TestFactory.TaxReporting;

internal static class GetBowlerYearlyEarningsQueryFactory
{
    public const int ValidYear = 2026;

    public static GetBowlerYearlyEarningsQuery Create(int? year = null, BowlerId? bowlerId = null)
        => new() { Year = year ?? ValidYear, BowlerId = bowlerId ?? BowlerId.New() };
}
