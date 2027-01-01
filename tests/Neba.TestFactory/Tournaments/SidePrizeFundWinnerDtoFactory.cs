using Neba.Api.Features.Tournaments.ListSidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundWinnerDtoFactory
{
    internal static SidePrizeFundWinnerDto Create(int? place = null, bool isScholarship = false)
        => new(SidePrizeFundIds.ValidBowlerId, "Dana Ruiz", place ?? 1, 600m, isScholarship, true);
}
