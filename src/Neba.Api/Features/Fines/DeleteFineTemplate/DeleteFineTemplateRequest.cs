using FastEndpoints;

namespace Neba.Api.Features.Fines.DeleteFineTemplate;

internal sealed class DeleteFineTemplateRequest
{
    [BindFrom("fineTemplateId")]
    public string FineTemplateId { get; set; } = string.Empty;
}
