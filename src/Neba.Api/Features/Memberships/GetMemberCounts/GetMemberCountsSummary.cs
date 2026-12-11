using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Memberships.GetMemberCounts;

namespace Neba.Api.Features.Memberships.GetMemberCounts;

internal sealed class GetMemberCountsSummary
    : Summary<GetMemberCountsEndpoint>
{
    public GetMemberCountsSummary()
    {
        Summary = "Counts a membership year's members.";
        Description = "Returns the total, the change on the year before, the count by month and where members live. excludeType leaves out yearly membership types by code. Requires the Memberships.View permission.";

        Response(200, "The counts.",
            contentType: MediaTypeNames.Application.Json,
            example: new MemberCountsResponse
            {
                AsOf = new DateOnly(2026, 6, 15),
                Total = 987,
                PriorTotalAtSameDate = 952,
                Months = [new MemberMonthResponse { MonthEnd = new DateOnly(2026, 1, 31), Count = 640, PriorCount = 612 }],
                States = [new MemberStateResponse { State = "CT", Count = 312 }]
            });
        Response(400, "The year or an excluded type is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Memberships.View permission.");
    }
}
