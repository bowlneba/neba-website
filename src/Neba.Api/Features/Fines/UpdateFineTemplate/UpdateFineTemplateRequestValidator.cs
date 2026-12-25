using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Fines.UpdateFineTemplate;

namespace Neba.Api.Features.Fines.UpdateFineTemplate;

internal sealed class UpdateFineTemplateRequestValidator
    : Validator<UpdateFineTemplateRequest>
{
    public UpdateFineTemplateRequestValidator()
    {
        RuleFor(r => r.FineTemplateId).IsUlid("Fine ID", "UpdateFineTemplateRequest.FineTemplateId");

        RuleFor(r => r.FineTemplate)
            .NotNull().WithErrorCode("UpdateFineTemplateRequest.FineTemplateRequired").WithMessage("Fine is required.")
            .SetValidator(new FineTemplateInputValidator());
    }
}