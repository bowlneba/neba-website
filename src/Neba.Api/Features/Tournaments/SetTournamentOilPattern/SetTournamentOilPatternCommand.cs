using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.SetTournamentOilPattern;

internal sealed record SetTournamentOilPatternCommand
    : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }

    public required OilPatternId OilPatternId { get; init; }

    public DateTimeOffset? RevealDateTime { get; init; }
}
