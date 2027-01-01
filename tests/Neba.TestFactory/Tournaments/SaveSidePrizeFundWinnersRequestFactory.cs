using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SaveSidePrizeFundWinnersRequestFactory
{
    public static SaveSidePrizeFundWinnersRequest Create(string? tournamentId = null, string? fundId = null, IReadOnlyCollection<SidePrizeFundWinnerInput>? winners = null)
        => new()
        {
            TournamentId = tournamentId ?? SidePrizeFundIds.ValidTournamentId,
            FundId = fundId ?? SidePrizeFundIds.ValidFundId,
            Winners = winners ?? [SidePrizeFundWinnerInputFactory.Create()]
        };
}
