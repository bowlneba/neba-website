using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

namespace Neba.TestFactory.TaxReporting;

internal static class GetBowlerYearlyEarningsRequestFactory
{
    // bowlerId takes the typed id; the request carries its string form.
    public static GetBowlerYearlyEarningsRequest Create(int? year = null, BowlerId? bowlerId = null)
        => new()
        {
            Year = year ?? GetBowlerYearlyEarningsQueryFactory.ValidYear,
            BowlerId = (bowlerId ?? BowlerId.New()).Value.ToString()
        };
}
