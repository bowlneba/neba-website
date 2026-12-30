using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListTournamentArtifacts;

/// <summary>Not an <c>ICachedQuery</c>, for the reason on <c>ListSquadScoresQuery</c>: a change must show at the next load.</summary>
internal sealed record ListTournamentArtifactsQuery
    : IQuery<ErrorOr<IReadOnlyCollection<TournamentArtifactDto>>>
{
    public required TournamentId TournamentId { get; init; }
}