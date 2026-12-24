using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.ListTournamentFines;

internal sealed class ListTournamentFinesSummary
    : Summary<ListTournamentFinesEndpoint>
{
    private const string ExampleId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public ListTournamentFinesSummary()
    {
        Summary = "Lists the fines given or paid at a tournament.";
        Description = "Each fine once, newest tournament first. Requires the Fines.View permission.";

        ExampleRequest = new ListTournamentFinesRequest { TournamentId = ExampleId };

        Response<CollectionResponse<BowlerFineResponse>>(200, "Lists the fines given or paid at a tournament.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<BowlerFineResponse>
            {
                Items =
                [
                    new BowlerFineResponse
                    {
                        Id = ExampleId,
                        BowlerId = ExampleId,
                        BowlerName = "Doe, Jane",
                        FineTemplateId = "01MAJNHX00GSTKNDXGQV1KTCZM",
                        Name = "Improper shirt",
                        Amount = 10m,
                        Status = "Unpaid",
                        GivenTournamentId = ExampleId,
                        GivenTournamentName = "January Singles",
                        GivenTournamentStartDate = new DateOnly(2027, 1, 9),
                        Version = 731
                    }
                ]
            });
        Response<ProblemDetails>(400, "The tournament ID is not a 26-character ULID.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.View permission.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}