using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.VerifyTinManually;

namespace Neba.Api.Features.TaxReporting.VerifyTinManually;

internal sealed class VerifyTinManuallySummary
    : Summary<VerifyTinManuallyEndpoint>
{
    public VerifyTinManuallySummary()
    {
        Summary = "Verifies a failed name and SSN pair by hand.";
        Description = "Marks the pair verified and makes the website the owner. Requires Tax.VerifyTin and a two-factor code from the last 15 minutes.";

        ExampleRequest = new VerifyTinManuallyRequest
        {
            BowlerId = "01000000000000000000000001",
            Verification = new VerifyTinManuallyInput
            {
                Reason = "Checked against a signed W-9.",
                Version = 1
            }
        };

        Response(204, "Done.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.VerifyTin, or no recent two-factor code.");
        Response(404, "No such bowler.");
        Response(409, "The record changed, or the match has not failed.");
    }
}
