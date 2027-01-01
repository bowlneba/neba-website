using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.EditSidePrizeFund;

internal sealed class EditSidePrizeFundSummary
    : Summary<EditSidePrizeFundEndpoint>
{
    public EditSidePrizeFundSummary()
    {
        Summary = "Changes a side prize fund.";
        Description = "For staff. Replaces the name, rules, money and places. Saved winners stay.";

        ExampleRequest = new EditSidePrizeFundRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            FundId = "01JSTX1234567890ABCDEFGH2K",
            Fund = new SidePrizeFundInput
            {
                Name = "Youth Prize Fund",
                MaximumAge = 17,
                MinimumAge = null,
                Gender = null,
                NebaMoney = 100m,
                Contributions = [new SidePrizeFundContributionInput { SponsorId = "01JSTX1234567890ABCDEFGH3M", Amount = 500m }],
                Places = [new SidePrizeFundPlaceInput { Place = 1, Amount = 600m }]
            }
        };

        Response(204, "The fund is changed.");
        Response<ProblemDetails>(400, "The request is not well formed.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage side prize funds.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament or fund was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The name is taken, or another save is running.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "The fund breaks a rule, or a sponsor does not exist.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
