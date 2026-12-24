using FastEndpoints;
using FluentValidation;

namespace Neba.Api.Features.Fines.DeleteFine;

internal sealed class DeleteFineRequestValidator
    : Validator<DeleteFineRequest>
{
    public DeleteFineRequestValidator()
    {
        RuleFor(r => r.FineId).IsUlid("Fine ID", "DeleteFineRequest.FineId");

        RuleFor(r => r.Version)
            .NotNull().WithErrorCode("DeleteFineRequest.VersionRequired").WithMessage("Version is required.");
    }
}
