using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class SavePrizeListRequestFactory
{
    public const string ValidTournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public static SavePrizeListRequest Create(string? tournamentId = null, PrizeListInput? prizeList = null)
        => new()
        {
            TournamentId = tournamentId ?? ValidTournamentId,
            PrizeList = prizeList ?? PrizeListInputFactory.Create()
        };
}
