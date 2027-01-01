using Neba.Api.Features.Tournaments.ListSidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class ListSidePrizeFundsRequestFactory
{
    internal static ListSidePrizeFundsRequest Create(string? tournamentId = null)
        => new()
        {
            TournamentId = tournamentId ?? SidePrizeFundIds.ValidTournamentId
        };
}
