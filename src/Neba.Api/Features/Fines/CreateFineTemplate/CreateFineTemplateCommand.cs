using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.CreateFineTemplate;

internal sealed record CreateFineTemplateCommand
    : ICommand<FineTemplateId>
{
    public required string Name { get; init; }

    public required string Description { get; init; }

    public required decimal DefaultAmount { get; init; }
}
