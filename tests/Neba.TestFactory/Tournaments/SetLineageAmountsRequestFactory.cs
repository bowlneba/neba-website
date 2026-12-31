using Neba.Api.Contracts.Tournaments.Lineage;

namespace Neba.TestFactory.Tournaments;

public static class SetLineageAmountsRequestFactory
{
    public const string ValidTournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public static SetLineageAmountsRequest Create(
        string? tournamentId = null,
        decimal? lineageRate = TournamentLineageFactory.ValidRate,
        decimal? trophyDonation = 50m,
        int? typedFinalsGames = null)
        => new()
        {
            TournamentId = tournamentId ?? ValidTournamentId,
            Amounts = new()
            {
                LineageRate = lineageRate,
                TrophyDonation = trophyDonation,
                TypedFinalsGames = typedFinalsGames
            }
        };
}
