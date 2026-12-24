using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Fines;

internal sealed record BowlerFineDto
{
    public required BowlerFineId Id { get; init; }
    public required BowlerId BowlerId { get; init; }
    public required Name BowlerName { get; init; }
    public required FineTemplateId FineTemplateId { get; init; }
    public required string Name { get; init; }
    public required decimal Amount { get; init; }
    public string? Note { get; init; }
    public required FineStatus Status { get; init; }
    public required TournamentId GivenTournamentId { get; init; }
    public required string GivenTournamentName { get; init; }
    public required DateOnly GivenTournamentStartDate { get; init; }
    public SquadId? GivenSquadId { get; init; }
    public DateTimeOffset? GivenSquadStartsAt { get; init; }
    public DateOnly? PaidOn { get; init; }
    public TournamentId? PaidTournamentId { get; init; }
    public string? PaidTournamentName { get; init; }
    public SquadId? PaidSquadId { get; init; }
    public DateTimeOffset? PaidSquadStartsAt { get; init; }
    public string? WaiveReason { get; init; }
    public required uint Version { get; init; }
}
