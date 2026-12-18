using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.SetTaxPayAmount;

namespace Neba.TestFactory.TaxReporting;

internal static class SetTaxPayAmountCommandFactory
{
    public const int ValidYear = 2026;
    public const string ValidUserId = FilingActorFactory.ValidId;
    public const string ValidUserName = FilingActorFactory.ValidName;

    public static SetTaxPayAmountCommand Create(
        BowlerId? bowlerId = null,
        int? year = null,
        decimal? amount = null,
        uint? expectedVersion = null,
        FilingCaller? caller = null)
        => new()
        {
            Year = year ?? ValidYear,
            BowlerId = bowlerId ?? BowlerId.New(),
            Amount = amount ?? TaxPayAmountFactory.ValidAmount,
            ExpectedVersion = expectedVersion,
            Caller = caller ?? new FilingCaller(Ulid.Parse(ValidUserId, null), ValidUserName)
        };
}
