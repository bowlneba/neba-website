using Neba.Api.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// Raised with <see cref="MatchPlayReplaced"/>, for Series placement. An event has one handler, so Series gets its own.
/// </summary>
public sealed record PlacementMatchPlayReplaced
    : IDomainEvent
{
    /// <summary>The tournament whose match play changed.</summary>
    public required TournamentId TournamentId { get; init; }
}