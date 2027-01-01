using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundContributionFactory
{
    internal static SidePrizeFundContribution Create(SponsorId? sponsorId = null, decimal? amount = null)
        => SidePrizeFundContribution.Create(SidePrizeFundContributionDefinitionFactory.Create(sponsorId, amount)).Value;
}