using Neba.Api.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Raised after the legacy score sync replaced scores of a finished tournament. Published by the job.</summary>
public sealed record FinishedScoresReplaced
    : IDomainEvent
{
    /// <summary>The tournament whose scores changed.</summary>
    public required TournamentId TournamentId { get; init; }
}
