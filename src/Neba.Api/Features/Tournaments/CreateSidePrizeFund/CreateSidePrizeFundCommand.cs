using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.CreateSidePrizeFund;

internal sealed record CreateSidePrizeFundCommand : ICommand<SidePrizeFundId>
{
    public required TournamentId TournamentId { get; init; }
    public required SidePrizeFundDefinition Fund { get; init; }
}
