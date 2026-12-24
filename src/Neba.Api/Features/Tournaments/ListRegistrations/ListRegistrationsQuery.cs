using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListRegistrations;

/// <summary>Not an <c>ICachedQuery</c>, for the reason on <c>ListLaneAssignmentsQuery</c>.</summary>
internal sealed record ListRegistrationsQuery
    : IQuery<ErrorOr<SquadRegistrationsDto>>
{
    public required TournamentId TournamentId { get; init; }

    public required SquadId SquadId { get; init; }
}
