using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordSummary : Summary<GetOilPatternRecordEndpoint>
{
    public GetOilPatternRecordSummary()
    {
        Summary = "Gets one oil pattern for staff.";
        Description = "Returns a pattern and the tournaments using it, revealed or not. Requires the OilPatterns.View permission.";

        ExampleRequest = new GetOilPatternRecordRequest { OilPatternId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E" };

        Response<OilPatternRecordResponse>(200, "The pattern.", contentType: MediaTypeNames.Application.Json,
            example: new OilPatternRecordResponse
            {
                OilPatternId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E",
                Name = "Dead Man's Curve V2",
                Length = 40,
                Volume = 25.5m,
                LeftRatio = 3.5m,
                RightRatio = 3.5m,
                LengthCategory = "Medium",
                RatioCategory = "Sport",
                Version = 731,
                Tournaments = []
            });
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(400, "The ID is not well formed.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(401, "No valid bearer token provided.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(403, "Authenticated user does not have the OilPatterns.View permission.", MediaTypeNames.Application.ProblemJson);
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(404, "No such pattern.", MediaTypeNames.Application.ProblemJson);
    }
}