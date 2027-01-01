using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class EditSidePrizeFundRequestFactory
{
    public static EditSidePrizeFundRequest Create(string? tournamentId = null, string? fundId = null, SidePrizeFundInput? fund = null)
        => new()
        {
            TournamentId = tournamentId ?? SidePrizeFundIds.ValidTournamentId,
            FundId = fundId ?? SidePrizeFundIds.ValidFundId,
            Fund = fund ?? SidePrizeFundInputFactory.Create()
        };
}
