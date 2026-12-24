using FastEndpoints;

namespace Neba.Api.Features.Fines.DeleteFineTemplate;

internal sealed class DeleteFineTemplateRequestValidator
    : Validator<DeleteFineTemplateRequest>
{
    public DeleteFineTemplateRequestValidator()
    {
        RuleFor(r => r.FineTemplateId).IsUlid("Fine ID", "DeleteFineTemplateRequest.FineTemplateId");
    }
}
