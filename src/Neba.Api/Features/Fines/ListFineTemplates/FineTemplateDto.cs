using Neba.Api.Features.Fines.Domain;

namespace Neba.Api.Features.Fines.ListFineTemplates;

internal sealed record FineTemplateDto
{
    public required FineTemplateId Id { get; init; }

    public required string Name { get; init; }

    public required string Description { get; init; }

    public required decimal DefaultAmount { get; init; }

    public required bool IsRetired { get; init; }

    public required bool HasBeenGiven { get; init; }

    public required uint Version { get; init; }
}
