using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Fines.EditFine;

namespace Neba.Api.Features.Fines.EditFine;

internal sealed class EditFineRequestValidator
    : Validator<EditFineRequest>
{
    public EditFineRequestValidator()
    {
        RuleFor(r => r.FineId).IsUlid("Fine ID", "EditFineRequest.FineId");

        RuleFor(r => r.Fine)
            .NotNull().WithErrorCode("EditFineRequest.FineRequired").WithMessage("Fine is required.")
            .SetValidator(new BowlerFineInputValidator());
    }
}