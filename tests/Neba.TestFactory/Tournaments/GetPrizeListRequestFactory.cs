using Neba.Api.Features.Tournaments.GetPrizeList;

namespace Neba.TestFactory.Tournaments;

public static class GetPrizeListRequestFactory
{
    internal static GetPrizeListRequest Create(string? tournamentId = null)
        => new() { TournamentId = tournamentId ?? SavePrizeListRequestFactory.ValidTournamentId };
}
