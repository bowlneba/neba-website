using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines.ListFineTemplates;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Fines.ListFineTemplates;

internal sealed class ListFineTemplatesSummary
    : Summary<ListFineTemplatesEndpoint>
{
    public ListFineTemplatesSummary()
    {
        Summary = "Lists the fines a bowler can be given.";
        Description = "Returns every entry in the list of fines, retired ones last. Requires the Fines.View permission.";

        Response<CollectionResponse<FineTemplateResponse>>(200, "The list of fines.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<FineTemplateResponse>
            {
                Items =
                [
                    new FineTemplateResponse
                    {
                        Id = "01MAJNHX00GSTKNDXGQV1KTCZM",
                        Name = "Improper shirt",
                        Description = "A shirt with no name.",
                        DefaultAmount = 10m,
                        IsRetired = false,
                        HasBeenGiven = true,
                        Version = 731
                    }
                ]
            });
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Fines.View permission.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
