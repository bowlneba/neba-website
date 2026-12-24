using ErrorOr;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.UpdateFineTemplate;

internal sealed record UpdateFineTemplateCommand
    : ICommand<Updated>
{
    public required FineTemplateId FineTemplateId { get; init; }

    public required uint Version { get; init; }

    public required string Name { get; init; }

    public required string Description { get; init; }

    public required decimal DefaultAmount { get; init; }

    public required bool IsRetired { get; init; }
}
