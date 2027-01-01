using Neba.Api.Features.Tournaments.ListSidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundDtoFactory
{
    internal static SidePrizeFundDto Create(string? name = null)
        => new(
            SidePrizeFundIds.ValidFundId, name ?? "Youth Prize Fund", null, 17, null, 100m, 600m,
            [SidePrizeFundContributionDtoFactory.Create()],
            [SidePrizeFundPlaceDtoFactory.Create()],
            [SidePrizeFundWinnerDtoFactory.Create()],
            [SidePrizeFundWinnerDtoFactory.Create(isScholarship: true)],
            [SidePrizeFundBowlerDtoFactory.Create()],
            [SidePrizeFundBowlerDtoFactory.Create(resultPlace: 20)]);
}
