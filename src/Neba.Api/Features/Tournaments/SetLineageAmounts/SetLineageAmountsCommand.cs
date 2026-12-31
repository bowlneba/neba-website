using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.SetLineageAmounts;

internal sealed record SetLineageAmountsCommand
    : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }
    public required decimal? LineageRate { get; init; }
    public required decimal? TrophyDonation { get; init; }
    public required int? TypedFinalsGames { get; init; }
}
