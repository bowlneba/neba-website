using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.CreateSidePrizeFund;

internal sealed class CreateSidePrizeFundSummary
    : Summary<CreateSidePrizeFundEndpoint>
{
    public CreateSidePrizeFundSummary()
    {
        Summary = "Adds a side prize fund to a tournament.";
        Description = "For staff. A fund has a name, who can win, sponsors and NEBA money, and places that add up to the money.";

        ExampleRequest = new CreateSidePrizeFundRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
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

        Response<CreatedSidePrizeFundResponse>(201, "The fund is added.",
            contentType: MediaTypeNames.Application.Json,
            example: new CreatedSidePrizeFundResponse { Id = "01JSTX1234567890ABCDEFGH2K" });
        Response<ProblemDetails>(400, "The request is not well formed.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage side prize funds.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The tournament is not a singles tournament, the name is taken, or another save is running.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "The fund breaks a rule, or a sponsor does not exist.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
