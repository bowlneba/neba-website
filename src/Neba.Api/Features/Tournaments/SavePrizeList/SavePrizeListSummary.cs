using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.PrizeList;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.SavePrizeList;

internal sealed class SavePrizeListSummary
    : Summary<SavePrizeListEndpoint>
{
    public SavePrizeListSummary()
    {
        Summary = "Saves a tournament's prize list.";
        Description = "For staff. Replaces the side prizes, splits the high side cut total and sets the changed scholarship ticks.";

        ExampleRequest = new SavePrizeListRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            PrizeList = new PrizeListInput
            {
                SidePrizes =
                [
                    new SidePrizeInput
                    {
                        Kind = SidePrizeKindValues.HighQualifier,
                        BowlerId = "01JSTX1234567890ABCDEFGH1J",
                        Amount = 75m
                    }
                ],
                PlaceMarks = []
            }
        };

        Response(204, "The list is saved.");
        Response<ProblemDetails>(400, "The request is not well formed.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage prize lists.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The tournament is not open for prizes, or another save is running.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "A prize breaks a rule.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
