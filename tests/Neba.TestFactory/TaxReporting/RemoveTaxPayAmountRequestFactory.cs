using Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;

namespace Neba.TestFactory.TaxReporting;

internal static class RemoveTaxPayAmountRequestFactory
{
    public static RemoveTaxPayAmountRequest Create(
        int? year = null,
        string? bowlerId = null,
        uint? version = null,
        bool withoutVersion = false)
        => new()
        {
            Year = year ?? RemoveTaxPayAmountCommandFactory.ValidYear,
            BowlerId = bowlerId ?? SetTaxPayAmountRequestFactory.ValidBowlerId,
            Version = withoutVersion ? null : version ?? RemoveTaxPayAmountCommandFactory.ValidVersion
        };
}
