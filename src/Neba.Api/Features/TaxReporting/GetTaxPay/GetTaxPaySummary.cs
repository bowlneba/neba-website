using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.GetTaxPay;

namespace Neba.Api.Features.TaxReporting.GetTaxPay;

internal sealed class GetTaxPaySummary
    : Summary<GetTaxPayEndpoint>
{
    public GetTaxPaySummary()
    {
        Summary = "Gets a year's pay amounts.";
        Description = "Returns each bowler's pay for the year with who entered it last, whether the year's entry count has changed since, and the version to send back on a change. Also says whether pay is marked complete. Requires the Tax.ViewReadiness permission.";

        ExampleRequest = new GetTaxPayRequest { Year = 2026 };

        Response(200, "Gets a year's pay amounts.",
            contentType: MediaTypeNames.Application.Json,
            example: new TaxPayResponse
            {
                Year = 2026,
                Threshold = 2000m,
                IsComplete = false,
                HasMarkedAmounts = false,
                Amounts =
                [
                    new TaxPayAmountResponse
                    {
                        BowlerId = "01JSTX1234567890ABCDEFGHIJ",
                        BowlerName = "Smith, Pat",
                        Amount = 1500m,
                        EntryCountWhenSet = 640,
                        IsCountChanged = false,
                        EnteredByName = "staff@example.com",
                        EnteredAtUtc = new DateTimeOffset(2026, 12, 20, 15, 0, 0, TimeSpan.Zero),
                        Version = 1234,
                        CanBeChosen = true,
                        NeedsCorrection = false
                    }
                ]
            });
        Response(400, "The year is not between 2000 and 2100.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}
