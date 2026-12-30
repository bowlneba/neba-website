using Neba.Api.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Raised when the data behind a completed tournament's finals reports may have changed.</summary>
public sealed record FinalsReportsOutdated
    : IDomainEvent
{
    /// <summary>The tournament whose reports are out of date.</summary>
    public required TournamentId TournamentId { get; init; }
}
