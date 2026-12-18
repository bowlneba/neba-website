using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.MarkTaxPayComplete;

internal sealed record MarkTaxPayCompleteCommand : ICommand<CompletedTaxPayDto>
{
    public required int Year { get; init; }

    public required bool AcknowledgeWarnings { get; init; }

    public required FilingCaller Caller { get; init; }
}
