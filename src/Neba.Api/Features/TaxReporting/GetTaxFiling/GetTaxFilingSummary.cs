using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxFiling;

internal sealed class GetTaxFilingSummary
    : Summary<GetTaxFilingEndpoint>
{
    public GetTaxFilingSummary()
    {
        Summary = "Gets a filing action and its results.";
        Description = "State, failure code and each return. Requires Tax.ViewReadiness.";
        Response<TaxFilingResponse>(200, "The filing.");
        Response(400, "The ID is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.ViewReadiness.");
        Response(404, "No such filing.");
    }
}