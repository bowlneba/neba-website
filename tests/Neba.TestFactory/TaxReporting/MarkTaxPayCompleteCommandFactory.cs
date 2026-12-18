using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.MarkTaxPayComplete;

namespace Neba.TestFactory.TaxReporting;

internal static class MarkTaxPayCompleteCommandFactory
{
    public const int ValidYear = 2026;

    public static MarkTaxPayCompleteCommand Create(int? year = null, bool? acknowledgeWarnings = null, FilingCaller? caller = null)
        => new()
        {
            Year = year ?? ValidYear,
            AcknowledgeWarnings = acknowledgeWarnings ?? false,
            Caller = caller ?? new FilingCaller(Ulid.Parse(SetTaxPayAmountCommandFactory.ValidUserId, null), SetTaxPayAmountCommandFactory.ValidUserName)
        };
}
