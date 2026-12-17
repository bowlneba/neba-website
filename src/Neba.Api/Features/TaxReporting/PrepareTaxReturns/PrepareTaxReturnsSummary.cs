using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

internal sealed class PrepareTaxReturnsSummary
    : Summary<PrepareTaxReturnsEndpoint>
{
    public PrepareTaxReturnsSummary()
    {
        Summary = "Prepares drafts for a form and year.";
        Description = "Queues a draft for every unblocked bowler. Requires Tax.File and a two-factor code from the last 15 minutes.";
        ExampleRequest = new PrepareTaxReturnsRequest
        {
            Year = 2026,
            Form = "1099-misc",
            Preparation = new PrepareTaxReturnsInput { OverrideReasons = [] },
        };
        Response<PrepareTaxReturnsResponse>(202, "Queued.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(409, "Too early, not ready, nothing to prepare, running, busy, not configured, a reason missing or unwanted, or an unknown bowler.");
        Response(422, "A stored name, address, email or amount cannot go on a return.");
    }
}