using Neba.Api.Contracts.Tournaments.GetTournament;

namespace Neba.TestFactory.Tournaments;

public static class TournamentSidePrizeFundWinnerResponseFactory
{
    public static TournamentSidePrizeFundWinnerResponse Create(string? bowlerId = null, string? name = null, int? place = null, decimal? amount = null)
        => new()
        {
            BowlerId = bowlerId ?? SidePrizeFundIds.ValidBowlerId,
            Name = name ?? "Dana Ruiz",
            Place = place ?? 1,
            Amount = amount ?? 600m
        };
}
