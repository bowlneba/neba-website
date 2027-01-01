using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.DeleteSidePrizeFund;

internal sealed record DeleteSidePrizeFundCommand : ICommand<Deleted>
{
    public required TournamentId TournamentId { get; init; }
    public required SidePrizeFundId FundId { get; init; }
}
