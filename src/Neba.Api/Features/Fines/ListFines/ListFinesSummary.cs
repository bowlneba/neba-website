using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.ListFines;

internal sealed class ListFinesSummary
    : Summary<ListFinesEndpoint>
{
    public ListFinesSummary()
    {
        Summary = "Lists a year's fines.";
        Description = "Fines given or paid in the year, and every unpaid fine. Requires the Fines.View permission.";

        ExampleRequest = new ListFinesRequest { Year = 2027, Status = "Unpaid" };

        Response<PaginationResponse<BowlerFineResponse>>(200, "One page of fines.",
            contentType: MediaTypeNames.Application.Json,
            example: new PaginationResponse<BowlerFineResponse>
            {
                Items =
                [
                    new BowlerFineResponse
                    {
                        Id = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
                        BowlerId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
                        BowlerName = "Doe, Jane",
                        FineTemplateId = "01MAJNHX00GSTKNDXGQV1KTCZM",
                        Name = "Improper shirt",
                        Amount = 10m,
                        Status = "Unpaid",
                        GivenTournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
                        GivenTournamentName = "January Singles",
                        GivenTournamentStartDate = new DateOnly(2027, 1, 9),
                        Version = 731
                    }
                ],
                TotalItems = 1,
                PageNumber = 1,
                PageSize = 25
            });
        Response<ProblemDetails>(400, "A value is out of range.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.View permission.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
