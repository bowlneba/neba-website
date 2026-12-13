using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.TaxReporting.CheckTin;

internal sealed class CheckTinRequestValidator
    : Validator<CheckTinRequest>
{
    public CheckTinRequestValidator()
        => RuleFor(r => r.BowlerId).IsTinBowlerId("CheckTinRequest");
}
