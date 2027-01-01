using Neba.Api.Features.Tournaments.GetTournament;

namespace Neba.TestFactory.Tournaments;

public static class TournamentSidePrizeFundSourceDtoFactory
{
    public static TournamentSidePrizeFundSourceDto Create(string? name = null, string? sponsorSlug = null, Uri? logoUrl = null, decimal? amount = null)
        => new()
        {
            Name = name ?? "Acme Lanes",
            SponsorSlug = sponsorSlug ?? "acme-lanes",
            LogoUrl = logoUrl,
            Amount = amount ?? 600m
        };
}
