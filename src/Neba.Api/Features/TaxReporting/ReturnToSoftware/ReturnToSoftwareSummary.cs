using FastEndpoints;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.ReturnToSoftware;

namespace Neba.Api.Features.TaxReporting.ReturnToSoftware;

internal sealed class ReturnToSoftwareSummary
    : Summary<ReturnToSoftwareEndpoint>
{
    public ReturnToSoftwareSummary()
    {
        Summary = "Gives a bowler back to the Software.";
        Description = "The next sync copies the Software's name and SSN again. Requires Tax.VerifyTin; a verified bowler also needs a two-factor code from the last 15 minutes.";

        ExampleRequest = new ReturnToSoftwareRequest
        {
            BowlerId = "01000000000000000000000001",
            NameOwner = new ReturnToSoftwareInput
            {
                Owner = NameOwnerValues.Software,
                Reason = "Verified the wrong bowler.",
                Version = 1
            }
        };

        Response(204, "Done.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.VerifyTin, or the bowler is verified and there is no recent two-factor code.");
        Response(404, "No such bowler.");
        Response(409, "The record changed, a check is waiting, it cannot be returned, or there is no Software record.");
    }
}