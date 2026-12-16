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

internal sealed class DiscardTaxReturnRequestValidator
    : Validator<DiscardTaxReturnRequest>
{
    public DiscardTaxReturnRequestValidator()
        => RuleFor(r => r.Id).IsFilingRecordId("DiscardTaxReturnRequest");
}
