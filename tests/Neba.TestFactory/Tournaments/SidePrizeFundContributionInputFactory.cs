using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundContributionInputFactory
{
    public static SidePrizeFundContributionInput Create(string? sponsorId = null, decimal? amount = null)
        => new()
        {
            SponsorId = sponsorId ?? SidePrizeFundIds.ValidSponsorId,
            Amount = amount ?? 500m
        };
}
