using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.CheckAllUnverifiedTins;

namespace Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;

internal sealed class CheckAllUnverifiedTinsSummary
    : Summary<CheckAllUnverifiedTinsEndpoint>
{
    public CheckAllUnverifiedTinsSummary()
    {
        Summary = "Checks every unverified reportable bowler of a year.";
        Description = "Queues a check for each bowler at or over the threshold who has an SSN, a try left and no check. Requires the Tax.VerifyTin permission.";

        ExampleRequest = new CheckAllUnverifiedTinsRequest { Year = 2026 };

        Response(202, "The checks are queued.",
            contentType: MediaTypeNames.Application.Json,
            example: new CheckAllUnverifiedTinsResponse { QueuedCount = 12 });
        Response(400, "The year is not between 2000 and 2100.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.VerifyTin permission.");
    }
}
