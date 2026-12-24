using ErrorOr;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.RecordFinePayment;

internal sealed record RecordFinePaymentCommand
    : ICommand<Updated>
{
    public required BowlerFineId FineId { get; init; }

    public required uint Version { get; init; }

    public required DateOnly PaidOn { get; init; }

    public TournamentId? TournamentId { get; init; }

    public SquadId? SquadId { get; init; }
}
