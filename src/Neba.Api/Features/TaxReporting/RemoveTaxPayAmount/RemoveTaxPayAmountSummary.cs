using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;

internal sealed class RemoveTaxPayAmountSummary
    : Summary<RemoveTaxPayAmountEndpoint>
{
    public RemoveTaxPayAmountSummary()
    {
        Summary = "Removes a bowler's pay for a year.";
        Description = "Send the Version from the last GET. Removing reopens the year's pay. An amount that is already gone succeeds. Requires the Tax.EnterPay permission.";

        ExampleRequest = new RemoveTaxPayAmountRequest { Year = 2026, BowlerId = "01000000000000000000000001", Version = 1234 };

        Response(204, "Removed, or it was already gone.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.EnterPay permission.");
        Response(409, "The amount changed since the last GET.");
    }
}
