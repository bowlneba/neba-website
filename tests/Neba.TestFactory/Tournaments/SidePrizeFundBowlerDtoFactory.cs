using Neba.Api.Features.Tournaments.ListSidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundBowlerDtoFactory
{
    internal static SidePrizeFundBowlerDto Create(int? resultPlace = null)
        => new(SidePrizeFundIds.ValidBowlerId, "Dana Ruiz", resultPlace ?? 12, true, true);
}
