using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.ResendBowlerAddress;

namespace Neba.TestFactory.Bowlers;

internal static class ResendBowlerAddressRequestFactory
{
    public static ResendBowlerAddressRequest Create(BowlerId? bowlerId = null)
        => new() { BowlerId = (bowlerId ?? BowlerId.New()).Value.ToString() };
}
