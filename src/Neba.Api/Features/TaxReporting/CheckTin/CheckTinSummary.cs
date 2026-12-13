using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.CheckTin;

namespace Neba.Api.Features.TaxReporting.CheckTin;

internal sealed class CheckTinSummary
    : Summary<CheckTinEndpoint>
{
    public CheckTinSummary()
    {
        Summary = "Checks one bowler's name and SSN with the IRS.";
        Description = "Sends the legal name and SSN on file to be checked. The answer usually comes later, so the status is often pending. Requires the Tax.VerifyTin permission.";

        ExampleRequest = new CheckTinRequest { BowlerId = "01000000000000000000000001" };

        Response(200, "Where the bowler stands.",
            contentType: MediaTypeNames.Application.Json,
            example: new TinCheckResponse { Status = TinStatusValues.Pending, TriesLeft = 2 });
        Response(400, "The bowler ID is not a ULID.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.VerifyTin permission.");
        Response(404, "No such bowler.");
        Response(409, "A check is waiting, the pair is verified, no try is left, no SSN is on file, or TaxBandits refused or could not be reached.");
    }
}
