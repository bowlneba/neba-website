using Neba.Api.Features.Tournaments.DeleteSidePrizeFund;

namespace Neba.TestFactory.Tournaments;

public static class DeleteSidePrizeFundRequestFactory
{
    internal static DeleteSidePrizeFundRequest Create(string? tournamentId = null, string? fundId = null)
        => new()
        {
            TournamentId = tournamentId ?? SidePrizeFundIds.ValidTournamentId,
            FundId = fundId ?? SidePrizeFundIds.ValidFundId
        };
}
