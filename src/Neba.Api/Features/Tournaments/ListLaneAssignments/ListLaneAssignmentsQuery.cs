using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

/// <summary>
/// Not an <c>ICachedQuery</c> on purpose: each copy of the API keeps its own memory cache, so another copy would go on
/// giving out old lanes after a change. The website reads once for each change, not once for each visitor.
/// </summary>
internal sealed record ListLaneAssignmentsQuery
    : IQuery<ErrorOr<LaneAssignmentsDto>>
{
    public required TournamentId Id { get; init; }
}
