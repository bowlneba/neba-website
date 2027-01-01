using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.EditSidePrizeFund;

internal sealed record EditSidePrizeFundCommand : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }
    public required SidePrizeFundId FundId { get; init; }
    public required SidePrizeFundDefinition Fund { get; init; }
}
