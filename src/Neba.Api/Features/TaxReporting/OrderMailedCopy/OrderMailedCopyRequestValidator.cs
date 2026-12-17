using ErrorOr;

using FastEndpoints;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.OrderMailedCopy;

internal sealed class OrderMailedCopyRequestValidator
    : Validator<OrderMailedCopyRequest>
{
    public OrderMailedCopyRequestValidator()
        => RuleFor(r => r.Id).IsFilingRecordId("OrderMailedCopyRequest");
}