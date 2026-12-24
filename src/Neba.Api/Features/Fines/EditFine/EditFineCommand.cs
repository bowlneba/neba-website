using ErrorOr;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.EditFine;

internal sealed record EditFineCommand
    : ICommand<Updated>
{
    public required BowlerFineId FineId { get; init; }

    public required uint Version { get; init; }

    public required FineTemplateId FineTemplateId { get; init; }

    public required decimal Amount { get; init; }

    public SquadId? SquadId { get; init; }

    public string? Note { get; init; }
}
