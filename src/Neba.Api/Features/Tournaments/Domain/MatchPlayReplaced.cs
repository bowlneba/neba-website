using Neba.Api.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Raised after a tournament's match play was replaced by the legacy sync. Published by the job.</summary>
public sealed record MatchPlayReplaced
    : IDomainEvent
{
    /// <summary>The tournament whose match play changed.</summary>
    public required TournamentId TournamentId { get; init; }
}
