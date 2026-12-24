using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Fines.WaiveFine;

namespace Neba.Api.Features.Fines.WaiveFine;

internal sealed class WaiveFineRequestValidator
    : Validator<WaiveFineRequest>
{
    public WaiveFineRequestValidator()
    {
        RuleFor(r => r.FineId).IsUlid("Fine ID", "WaiveFineRequest.FineId");

        RuleFor(r => r.Waiver)
            .NotNull().WithErrorCode("WaiveFineRequest.WaiverRequired").WithMessage("Waiver is required.")
            .SetValidator(new FineWaiverInputValidator());
    }
}