using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.DiscardTaxReturnDrafts;

internal sealed class DiscardTaxReturnDraftsSummary
    : Summary<DiscardTaxReturnDraftsEndpoint>
{
    public DiscardTaxReturnDraftsSummary()
    {
        Summary = "Discards every unsent draft of a form and year.";
        Description = "Deletes drafts at TaxBandits, never a sent return. Requires Tax.File and a recent two-factor code.";
        Response(204, "Discarded, or there were none.");
        Response(400, "The year or form is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(409, "Running, busy, not confirmed, or already sent.");
    }
}
