using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.GiveFine;

internal sealed record GiveFineCommand
    : ICommand<BowlerFineId>
{
    public required TournamentId TournamentId { get; init; }

    public required BowlerId BowlerId { get; init; }

    public required FineTemplateId FineTemplateId { get; init; }

    public required decimal Amount { get; init; }

    public SquadId? SquadId { get; init; }

    public string? Note { get; init; }
}
