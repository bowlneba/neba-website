using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.RemoveTournamentOilPattern;

internal sealed record RemoveTournamentOilPatternCommand
    : ICommand<Deleted>
{
    public required TournamentId TournamentId { get; init; }
}
