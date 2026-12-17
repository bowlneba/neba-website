using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

internal sealed class FileTaxReturnsSummary
    : Summary<FileTaxReturnsEndpoint>
{
    public FileTaxReturnsSummary()
    {
        Summary = "Sends the drafts of a form and year.";
        Description = "Queues the send, which cannot be undone. Requires Tax.File and a two-factor code from the last 15 minutes.";
        ExampleRequest = new FileTaxReturnsRequest
        {
            Year = 2026,
            Form = "1099-misc",
            Transmission = new FileTaxReturnsInput { ExpectedCount = 30 },
        };
        Response<FileTaxReturnsResponse>(202, "Queued.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.File, or no recent two-factor code.");
        Response(409, "No drafts, out of date, not ready, count differs, running or busy.");
    }
}