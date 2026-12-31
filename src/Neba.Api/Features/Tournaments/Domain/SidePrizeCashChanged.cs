using Neba.Api.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Raised when the side cash that counts toward season winnings changes.</summary>
public sealed record SidePrizeCashChanged : IDomainEvent
{
    /// <summary>The tournament whose side cash changed.</summary>
    public required TournamentId TournamentId { get; init; }
}
