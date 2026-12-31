using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class MakePrizeListRequestFactory
{
    public static MakePrizeListRequest Create(string? tournamentId = null)
        => new() { TournamentId = tournamentId ?? SavePrizeListRequestFactory.ValidTournamentId };
}
