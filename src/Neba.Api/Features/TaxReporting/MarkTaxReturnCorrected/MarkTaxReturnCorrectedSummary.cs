using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Auditing;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.MarkTaxReturnCorrected;

internal sealed class MarkTaxReturnCorrectedSummary
    : Summary<MarkTaxReturnCorrectedEndpoint>
{
    public MarkTaxReturnCorrectedSummary()
    {
        Summary = "Records that a return was corrected in TaxBandits.";
        Description = "Clears the flag until earnings change again. Requires Tax.File and a recent two-factor code.";
        Response(204, "Marked, or already marked.");
        Response(400, "The ID is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(404, "No such return.");
        Response(409, "The return is not sent or not flagged, or another action is in progress.");
    }
}