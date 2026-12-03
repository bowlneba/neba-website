using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.GetBowlerAddress;

namespace Neba.TestFactory.Bowlers;

internal static class GetBowlerAddressQueryFactory
{
    public static GetBowlerAddressQuery Create(BowlerId? bowlerId = null)
        => new() { BowlerId = bowlerId ?? BowlerId.New() };
}
