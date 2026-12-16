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

internal sealed class DiscardTaxReturnDraftsRequestValidator
    : Validator<DiscardTaxReturnDraftsRequest>
{
    public DiscardTaxReturnDraftsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("DiscardTaxReturnDraftsRequest");
        RuleFor(r => r.Form).IsTaxForm("DiscardTaxReturnDraftsRequest");
    }
}
