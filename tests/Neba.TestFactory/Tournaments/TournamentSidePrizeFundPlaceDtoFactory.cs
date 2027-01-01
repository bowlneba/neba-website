using Neba.Api.Features.Tournaments.GetTournament;

namespace Neba.TestFactory.Tournaments;

public static class TournamentSidePrizeFundPlaceDtoFactory
{
    public const int ValidPlace = 1;
    public const decimal ValidAmount = 600m;

    public static TournamentSidePrizeFundPlaceDto Create(int? place = null, decimal? amount = null)
        => new() { Place = place ?? ValidPlace, Amount = amount ?? ValidAmount };
}