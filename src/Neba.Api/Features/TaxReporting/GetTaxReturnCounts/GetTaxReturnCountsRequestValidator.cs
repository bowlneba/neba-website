using FastEndpoints;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxReturnCounts;

internal sealed class GetTaxReturnCountsRequestValidator
    : Validator<GetTaxReturnCountsRequest>
{
    public GetTaxReturnCountsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetTaxReturnCountsRequest");
        RuleFor(r => r.Form).IsTaxForm("GetTaxReturnCountsRequest");
    }
}
