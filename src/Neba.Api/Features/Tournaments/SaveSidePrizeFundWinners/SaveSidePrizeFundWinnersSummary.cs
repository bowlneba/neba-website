using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.SaveSidePrizeFundWinners;

internal sealed class SaveSidePrizeFundWinnersSummary
    : Summary<SaveSidePrizeFundWinnersEndpoint>
{
    public SaveSidePrizeFundWinnersSummary()
    {
        Summary = "Saves a side prize fund's winners.";
        Description = "For staff. Replaces every winner of the fund. The tournament must be completed with results.";

        ExampleRequest = new SaveSidePrizeFundWinnersRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            FundId = "01JSTX1234567890ABCDEFGH2K",
            Winners = [new SidePrizeFundWinnerInput { BowlerId = "01JSTX1234567890ABCDEFGH4N", Place = 1, Amount = 600m, IsScholarship = true }]
        };

        Response(204, "The winners are saved.");
        Response<ProblemDetails>(400, "The request is not well formed.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage side prize funds.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament or fund was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "Winners cannot be chosen yet, or another save is running.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "A winner breaks a rule.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
