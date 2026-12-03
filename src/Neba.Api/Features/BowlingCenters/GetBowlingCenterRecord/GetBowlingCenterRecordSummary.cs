using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.Contact;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordSummary
    : Summary<GetBowlingCenterRecordEndpoint>
{
    public GetBowlingCenterRecordSummary()
    {
        Summary = "Gets one bowling center for staff.";
        Description = "Returns a bowling center, open or not. Requires the BowlingCenters.ViewCenters permission.";

        ExampleRequest = new GetBowlingCenterRecordRequest { CertificationNumber = "12345" };

        Response(200, "The center.",
            contentType: MediaTypeNames.Application.Json,
            example: new BowlingCenterRecordResponse
            {
                CertificationNumber = "12345",
                Name = "Example Lanes",
                Status = "Open",
                Street = "200 Example Street",
                City = "Springfield",
                Region = "MA",
                Country = "US",
                PostalCode = "01103",
                Latitude = 42.1015,
                Longitude = -72.5898,
                PhoneNumbers = [new PhoneNumberResponse { PhoneNumberType = "Work", PhoneNumber = "14135550100" }],
                LaneRanges = [new BowlingCenterRecordLaneRangeResponse { StartLane = 1, EndLane = 24, PinFallType = "Free Fall" }],
                Version = 1
            });
        Response(400, "The certification number is missing or too long.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the BowlingCenters.ViewCenters permission.");
        Response(404, "No such center.");
    }
}