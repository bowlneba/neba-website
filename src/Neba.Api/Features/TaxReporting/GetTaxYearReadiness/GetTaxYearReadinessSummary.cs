using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;

namespace Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

internal sealed class GetTaxYearReadinessSummary
    : Summary<GetTaxYearReadinessEndpoint>
{
    public GetTaxYearReadinessSummary()
    {
        Summary = "Checks whether a tax year is ready to file.";
        Description = "Returns every failing or warning check. Always 200: a year that is not ready lists its failing checks. Readiness only blocks filing. Requires the Tax.ViewReadiness permission.";

        ExampleRequest = new GetTaxYearReadinessRequest { Year = 2026 };

        Response(200, "The year's readiness.",
            contentType: MediaTypeNames.Application.Json,
            example: new TaxYearReadinessResponse
            {
                Year = 2026,
                IsReady = false,
                Checks =
                [
                    new ReadinessCheckResponse
                    {
                        Kind = ReadinessCheckKindValues.ResultsNotRecorded,
                        Severity = ReadinessSeverityValues.Blocking,
                        Message = "This tournament is finished, but its results are not recorded.",
                        SubjectId = "01000000000000000000000001",
                        SubjectName = "Sample Open",
                        Details = [new ReadinessDetailResponse { Date = new DateOnly(2026, 3, 15) }]
                    }
                ]
            });
        Response(400, "The year is not between 2000 and 2100.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}
