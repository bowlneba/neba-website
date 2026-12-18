using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;

namespace Neba.TestFactory.TaxReporting;

internal static class RemoveTaxPayAmountCommandFactory
{
    public const int ValidYear = 2026;
    public const uint ValidVersion = 1234;

    public static RemoveTaxPayAmountCommand Create(
        BowlerId? bowlerId = null,
        int? year = null,
        uint? version = null,
        FilingCaller? caller = null)
        => new()
        {
            Year = year ?? ValidYear,
            BowlerId = bowlerId ?? BowlerId.New(),
            Version = version ?? ValidVersion,
            Caller = caller ?? new FilingCaller(Ulid.Parse(SetTaxPayAmountCommandFactory.ValidUserId, null), SetTaxPayAmountCommandFactory.ValidUserName)
        };
}
