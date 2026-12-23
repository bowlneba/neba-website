using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed class UpdateOilPatternSummary : Summary<UpdateOilPatternEndpoint>
{
    public UpdateOilPatternSummary()
    {
        Summary = "Updates an oil pattern.";
        Description = "Changes a pattern, including one in use. The Kegel ID is checked when it or the name changes. Requires the OilPatterns.Edit permission.";

        ExampleRequest = new UpdateOilPatternRequest
        {
            OilPatternId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E",
            Version = 731,
            OilPattern = new OilPatternInput
            {
                Name = "Dead Man's Curve V2",
                Length = 40,
                Volume = 25.5m,
                LeftRatio = 3.5m,
                RightRatio = 3.5m
            }
        };

        Response<UpdatedOilPatternResponse>(200, "Saved.", contentType: MediaTypeNames.Application.Json,
            example: new UpdatedOilPatternResponse { Warnings = [] });
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(400, "The request is not well formed.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(401, "No valid bearer token provided.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(403, "Authenticated user does not have the OilPatterns.Edit permission.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(404, "No such pattern.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(409, "The pattern changed since it was opened, or the Kegel ID is taken.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(422, "A value breaks a domain rule, or the Kegel ID does not open a pattern.", MediaTypeNames.Application.ProblemJson);
    }
}