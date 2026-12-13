using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxProfile;

namespace Neba.Api.Features.TaxReporting.GetTaxProfile;

internal sealed class GetTaxProfileSummary
    : Summary<GetTaxProfileEndpoint>
{
    public GetTaxProfileSummary()
    {
        Summary = "Gets a bowler's tax record.";
        Description = "Returns the bowler's legal name, TIN status, tries left, differences from the Software, and the actions staff took. Never SSN digits. Requires the Tax.ViewReadiness permission.";

        ExampleRequest = new GetTaxProfileRequest { BowlerId = "01000000000000000000000001" };

        Response(200, "The record.",
            contentType: MediaTypeNames.Application.Json,
            example: new TaxProfileResponse
            {
                BowlerId = "01000000000000000000000001",
                HasSoftwareRecord = true,
                FirstName = "Pat",
                LastName = "Sample",
                Status = TinStatusValues.Failed,
                Owner = NameOwnerValues.Software,
                TriesLeft = 2,
                Differences = [],
                History = [],
                Version = 1234
            });
        Response(400, "The bowler ID is not a ULID.");
        Response(404, "No such bowler.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}
