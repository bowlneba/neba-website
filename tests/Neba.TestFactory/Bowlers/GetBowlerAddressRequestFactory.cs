using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.GetBowlerAddress;

namespace Neba.TestFactory.Bowlers;

internal static class GetBowlerAddressRequestFactory
{
    public static GetBowlerAddressRequest Create(BowlerId? bowlerId = null)
        => new() { BowlerId = (bowlerId ?? BowlerId.New()).Value.ToString() };
}
