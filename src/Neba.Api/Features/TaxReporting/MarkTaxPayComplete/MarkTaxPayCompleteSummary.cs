using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;

namespace Neba.Api.Features.TaxReporting.MarkTaxPayComplete;

internal sealed class MarkTaxPayCompleteSummary
    : Summary<MarkTaxPayCompleteEndpoint>
{
    public MarkTaxPayCompleteSummary()
    {
        Summary = "Marks a year's pay complete.";
        Description = "Warns when the entry count is not final or an amount was saved at another count; send acknowledgeWarnings to mark anyway. A later add, change or removal reopens the year. Requires the Tax.EnterPay permission.";

        ExampleRequest = new MarkTaxPayCompleteRequest
        {
            Year = 2026,
            Completion = new MarkTaxPayCompleteInput { AcknowledgeWarnings = false }
        };

        Response(200, "Marked complete, or already complete.",
            contentType: MediaTypeNames.Application.Json,
            example: new MarkTaxPayCompleteResponse
            {
                CompletedByName = "staff@example.com",
                CompletedAtUtc = new DateTimeOffset(2027, 1, 5, 15, 0, 0, TimeSpan.Zero)
            });
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.EnterPay permission.");
        Response(409, "The count is not final or an amount is marked and the warnings were not acknowledged, or another person marked the year at the same time.");
    }
}
