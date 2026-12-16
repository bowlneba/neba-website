using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetTaxReturnCounts;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxReturnCounts;

internal sealed class GetTaxReturnCountsSummary
    : Summary<GetTaxReturnCountsEndpoint>
{
    public GetTaxReturnCountsSummary()
    {
        Summary = "Counts returns that need attention.";
        Description = "Rejected, refused and changed returns. Requires Tax.ViewReadiness.";
        Response<TaxReturnCountsResponse>(200, "The counts.");
        Response(400, "The year or form is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.ViewReadiness.");
    }
}
