using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.ChangeLegalName;

namespace Neba.Api.Features.TaxReporting.ChangeLegalName;

internal sealed class ChangeLegalNameSummary
    : Summary<ChangeLegalNameEndpoint>
{
    public ChangeLegalNameSummary()
    {
        Summary = "Changes a verified bowler's legal name.";
        Description = "Changes a name the website owns. More than a change of case means the pair must be checked again. Requires Tax.VerifyTin and a two-factor code from the last 15 minutes.";

        ExampleRequest = new ChangeLegalNameRequest
        {
            BowlerId = "01000000000000000000000001",
            LegalName = new ChangeLegalNameInput
            {
                FirstName = "Pat",
                LastName = "Sample",
                Reason = "Married",
                Version = 1
            }
        };

        Response(204, "Done.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.VerifyTin, or no recent two-factor code.");
        Response(404, "No such bowler.");
        Response(409, "The record changed, a check is waiting, or the Software owns the name.");
        Response(422, "The legal name is unchanged or not valid.");
    }
}
