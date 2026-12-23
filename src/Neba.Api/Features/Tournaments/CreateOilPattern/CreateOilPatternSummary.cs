using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.OilPatterns.CreateOilPattern;

namespace Neba.Api.Features.Tournaments.CreateOilPattern;

internal sealed class CreateOilPatternSummary : Summary<CreateOilPatternEndpoint>
{
    public CreateOilPatternSummary()
    {
        Summary = "Creates an oil pattern.";
        Description = "Creates a reusable oil pattern catalog entry with its length, volume, and left/right ratios. Length and ratio categories are derived automatically. Requires the OilPatterns.Create permission.";

#pragma warning disable S1075 // URIs should not be hardcoded
        Response<CreatedOilPatternResponse>(201, "Oil pattern created.",
            contentType: MediaTypeNames.Application.Json,
            example: new CreatedOilPatternResponse
            {
                OilPatternId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E",
                Name = "Kegel Main Street",
                Length = 40,
                LengthCategory = "Medium",
                RatioCategory = "Sport",
                Warnings = []
            });
#pragma warning restore S1075 // URIs should not be hardcoded

        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(400, "Name, length, volume, or a ratio field failed structural validation (e.g. missing, too long, too large, or negative).", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(401, "No valid bearer token provided.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(403, "Authenticated user does not have the OilPatterns.Create permission.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(409, "A pattern with the given Kegel ID already exists.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(422, "A value breaks a domain rule, or the Kegel ID does not open a pattern.", MediaTypeNames.Application.ProblemJson);
    }
}