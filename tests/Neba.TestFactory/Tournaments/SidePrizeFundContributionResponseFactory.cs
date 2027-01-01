using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundContributionResponseFactory
{
    public static SidePrizeFundContributionResponse Create(string? sponsorId = null, string? sponsorName = null, decimal? amount = null)
        => new()
        {
            SponsorId = sponsorId ?? SidePrizeFundIds.ValidSponsorId,
            SponsorName = sponsorName ?? "Acme Lanes",
            Amount = amount ?? 500m
        };
}
