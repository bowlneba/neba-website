using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;

namespace Neba.TestFactory.TaxReporting;

internal static class SetTaxPayAmountRequestFactory
{
    public const string ValidBowlerId = "01JSTX1234567890ABCDEFGHJK";

    public static SetTaxPayAmountRequest Create(
        int? year = null,
        string? bowlerId = null,
        decimal? amount = null,
        uint? expectedVersion = null)
        => new()
        {
            Year = year ?? SetTaxPayAmountCommandFactory.ValidYear,
            BowlerId = bowlerId ?? ValidBowlerId,
            Pay = new SetTaxPayAmountInput
            {
                Amount = amount ?? TaxPayAmountFactory.ValidAmount,
                ExpectedVersion = expectedVersion
            }
        };
}
