using Neba.Api.Features.Tournaments.ListTournamentsInSeason;

namespace Neba.TestFactory.Tournaments;

public static class SeasonTournamentSidePrizeFundDtoFactory
{
    public static SeasonTournamentSidePrizeFundDto Create(string? name = null, decimal? total = null, IReadOnlyCollection<string>? sponsorNames = null)
        => new()
        {
            Name = name ?? "Youth Prize Fund",
            Total = total ?? 600m,
            SponsorNames = sponsorNames ?? ["Acme Lanes"]
        };
}
