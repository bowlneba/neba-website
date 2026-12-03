using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.ResendBowlerAddress;

namespace Neba.TestFactory.Bowlers;

internal static class ResendBowlerAddressCommandFactory
{
    public static ResendBowlerAddressCommand Create(BowlerId? bowlerId = null)
        => new() { BowlerId = bowlerId ?? BowlerId.New() };
}
