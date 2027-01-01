using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.SaveSidePrizeFundWinners;

internal sealed record SaveSidePrizeFundWinnersCommand : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }
    public required SidePrizeFundId FundId { get; init; }
    public required IReadOnlyCollection<SidePrizeFundWinnerDefinition> Winners { get; init; }
}
