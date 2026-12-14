using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.ChangeLegalName;

namespace Neba.Api.Features.TaxReporting.ChangeLegalName;

internal sealed class ChangeLegalNameSummary
    : Summary<ChangeLegalNameEndpoint>
{
    public ChangeLegalNameSummary()
    {
        Summary = "Changes a bowler's legal name and nickname.";
        Description = "A new legal name is kept by the website, and more than a change of case means the pair must be checked again. A nickname change alone affects neither. Requires Tax.VerifyTin; changing the legal name of a verified bowler also needs a two-factor code from the last 15 minutes.";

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
        Response(403, "Missing Tax.VerifyTin, or the bowler is verified and there is no recent two-factor code.");
        Response(404, "No such bowler.");
        Response(409, "The record changed, a check is waiting, or no SSN is on file.");
        Response(422, "The name is unchanged or not valid.");
    }
}