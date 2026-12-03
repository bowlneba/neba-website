using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.TestFactory.Bowlers;

public static class SaveBowlerAddressRequestFactory
{
    public static SaveBowlerAddressRequest Create(
        BowlerId? bowlerId = null,
        SaveBowlerAddressInput? address = null)
        => new()
        {
            BowlerId = (bowlerId ?? Neba.Api.Features.Bowlers.Domain.BowlerId.New()).Value.ToString(),
            Address = address ?? SaveBowlerAddressInputFactory.Create()
        };
}
