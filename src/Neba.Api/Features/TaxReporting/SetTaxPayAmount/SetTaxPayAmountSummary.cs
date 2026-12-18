using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;

namespace Neba.Api.Features.TaxReporting.SetTaxPayAmount;

internal sealed class SetTaxPayAmountSummary
    : Summary<SetTaxPayAmountEndpoint>
{
    public SetTaxPayAmountSummary()
    {
        Summary = "Adds or changes a bowler's pay for a year.";
        Description = "One amount per bowler per year, above zero. Send the Version from the last GET to change an amount, or leave it out to add one. The year's current entry count is saved with the amount. An add or a changed value reopens the year's pay; saving the same value does not. Requires the Tax.EnterPay permission.";

        ExampleRequest = new SetTaxPayAmountRequest
        {
            Year = 2026,
            BowlerId = "01000000000000000000000001",
            Pay = new SetTaxPayAmountInput { Amount = 2500m, ExpectedVersion = null }
        };

        Response(200, "Saved.",
            contentType: MediaTypeNames.Application.Json,
            example: new SetTaxPayAmountResponse
            {
                Amount = 2500m,
                EntryCountWhenSet = 640,
                EnteredByName = "staff@example.com",
                EnteredAtUtc = new DateTimeOffset(2026, 12, 20, 15, 0, 0, TimeSpan.Zero),
                Version = 1235,
                YearReopened = false
            });
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.EnterPay permission.");
        Response(404, "The bowler was not found.");
        Response(409, "An amount already exists, or it changed or was removed since the last GET.");
        Response(422, "The bowler cannot be chosen.");
    }
}
