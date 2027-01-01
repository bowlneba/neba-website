using Neba.Api.Contracts.Tournaments.GetTournament;

namespace Neba.TestFactory.Tournaments;

public static class TournamentSidePrizeFundSourceResponseFactory
{
    public static TournamentSidePrizeFundSourceResponse Create(string? name = null, string? sponsorSlug = null, Uri? logoUrl = null, decimal? amount = null)
        => new()
        {
            Name = name ?? "Acme Lanes",
            SponsorSlug = sponsorSlug ?? "acme-lanes",
            LogoUrl = logoUrl,
            Amount = amount ?? 600m
        };
}
