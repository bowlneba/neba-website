using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.SetScholarships;

namespace Neba.Api.Features.TaxReporting.SetScholarships;

internal sealed class SetScholarshipsSummary
    : Summary<SetScholarshipsEndpoint>
{
    public SetScholarshipsSummary()
    {
        Summary = "Marks or clears a bowler's tournament prizes as scholarship money.";
        Description = "A scholarship (SMART) prize does not count toward the year's 1099 earnings or threshold. Only a bowler under 18 on January 1 of the year can be marked. Every change is saved, or none is. Requires Tax.File.";

        ExampleRequest = new SetScholarshipsRequest
        {
            Year = 2026,
            BowlerId = "01000000000000000000000001",
            Scholarships = new SetScholarshipsInput
            {
                Marks = [new ScholarshipMarkInput { TournamentId = "01000000000000000000000002", IsScholarship = true }]
            }
        };

        Response(204, "Done.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.File permission.");
        Response(404, "The bowler has no result in one of those tournaments in that year.");
        Response(409, "A result paid nothing, or the bowler cannot take scholarship money.");
    }
}
