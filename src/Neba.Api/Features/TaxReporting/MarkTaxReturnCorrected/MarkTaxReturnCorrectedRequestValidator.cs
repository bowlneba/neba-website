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

internal sealed class MarkTaxReturnCorrectedRequestValidator
    : Validator<MarkTaxReturnCorrectedRequest>
{
    public MarkTaxReturnCorrectedRequestValidator()
        => RuleFor(r => r.Id).IsFilingRecordId("MarkTaxReturnCorrectedRequest");
}