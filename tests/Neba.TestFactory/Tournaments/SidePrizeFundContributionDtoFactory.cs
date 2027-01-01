using Neba.Api.Features.Tournaments.ListSidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundContributionDtoFactory
{
    internal static SidePrizeFundContributionDto Create(decimal? amount = null)
        => new(SidePrizeFundIds.ValidSponsorId, "Acme Lanes", amount ?? 500m);
}
