using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.DiscardTaxReturn;

internal sealed class DiscardTaxReturnSummary
    : Summary<DiscardTaxReturnEndpoint>
{
    public DiscardTaxReturnSummary()
    {
        Summary = "Discards one unsent draft.";
        Description = "Deletes the draft at TaxBandits, never a sent return. Requires Tax.File and a recent two-factor code.";
        Response(204, "Discarded, or already gone.");
        Response(400, "The ID is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(409, "Not a draft, not confirmed, already sent, running or busy.");
    }
}
