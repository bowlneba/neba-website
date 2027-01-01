using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class CreateSidePrizeFundRequestFactory
{
    public static CreateSidePrizeFundRequest Create(string? tournamentId = null, SidePrizeFundInput? fund = null)
        => new()
        {
            TournamentId = tournamentId ?? SidePrizeFundIds.ValidTournamentId,
            Fund = fund ?? SidePrizeFundInputFactory.Create()
        };
}
