using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.SetTournamentSideCuts;

internal sealed record SetTournamentSideCutsCommand
    : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }

    public required IReadOnlyCollection<TournamentSideCutSetting> SideCuts { get; init; }
}
