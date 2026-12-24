using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Fines.CreateFineTemplate;

namespace Neba.Api.Features.Fines.CreateFineTemplate;

internal sealed class CreateFineTemplateRequestValidator
    : Validator<CreateFineTemplateRequest>
{
    public CreateFineTemplateRequestValidator()
    {
        RuleFor(r => r.FineTemplate)
            .NotNull().WithErrorCode("CreateFineTemplateRequest.FineTemplateRequired").WithMessage("Fine is required.")
            .SetValidator(new FineTemplateInputValidator());
    }
}