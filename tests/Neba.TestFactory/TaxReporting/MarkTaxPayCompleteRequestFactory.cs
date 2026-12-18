using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;

namespace Neba.TestFactory.TaxReporting;

internal static class MarkTaxPayCompleteRequestFactory
{
    public static MarkTaxPayCompleteRequest Create(int? year = null, bool? acknowledgeWarnings = null)
        => new()
        {
            Year = year ?? MarkTaxPayCompleteCommandFactory.ValidYear,
            Completion = new MarkTaxPayCompleteInput { AcknowledgeWarnings = acknowledgeWarnings ?? false }
        };
}
