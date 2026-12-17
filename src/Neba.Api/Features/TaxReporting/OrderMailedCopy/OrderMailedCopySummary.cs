using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.OrderMailedCopy;

internal sealed class OrderMailedCopySummary
    : Summary<OrderMailedCopyEndpoint>
{
    public OrderMailedCopySummary()
    {
        Summary = "Orders a mailed copy of a sent return.";
        Description = "For an email-only return with no consent. Requires Tax.File and a recent two-factor code.";
        Response(202, "Ordered.");
        Response(204, "Already ordered.");
        Response(400, "The ID is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(404, "No such return.");
        Response(409, "Not sent, not yet allowed, consented, result unknown, or busy.");
    }
}