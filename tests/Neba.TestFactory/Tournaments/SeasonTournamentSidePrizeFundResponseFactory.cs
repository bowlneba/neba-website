using Neba.Api.Contracts.Seasons.ListTournamentsInSeason;

namespace Neba.TestFactory.Tournaments;

public static class SeasonTournamentSidePrizeFundResponseFactory
{
    public static SeasonTournamentSidePrizeFundResponse Create(string? name = null, decimal? total = null, IReadOnlyCollection<string>? sponsorNames = null)
        => new()
        {
            Name = name ?? "Youth Prize Fund",
            Total = total ?? 600m,
            SponsorNames = sponsorNames ?? ["Acme Lanes"]
        };
}
