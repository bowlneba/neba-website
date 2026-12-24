using ErrorOr;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.DeleteFineTemplate;

internal sealed record DeleteFineTemplateCommand
    : ICommand<Deleted>
{
    public required FineTemplateId FineTemplateId { get; init; }
}
