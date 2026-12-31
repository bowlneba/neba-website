using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Tournaments.Lineage;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.SetLineageAmounts;

internal sealed class SetLineageAmountsSummary
    : Summary<SetLineageAmountsEndpoint>
{
    public SetLineageAmountsSummary()
    {
        Summary = "Saves a tournament's lineage amounts.";
        Description = "For staff. Saves the lineage rate, the trophy donation and, where allowed, the finals games.";

        ExampleRequest = new SetLineageAmountsRequest
        {
            TournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            Amounts = new() { LineageRate = 3.50m, TrophyDonation = 50m }
        };

        Response(204, "The amounts were saved.");
        Response<ProblemDetails>(400, "The request is not well formed.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "Not signed in.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "The caller may not manage lineage.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(409, "The tournament was cancelled, finals games may not be typed, or a save is running.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(422, "An amount is out of range.",
            contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(500, "The amounts could not be saved.",
            contentType: MediaTypeNames.Application.ProblemJson);
    }
}
